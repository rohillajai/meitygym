import { Router } from "express";
import multer from "multer";
import path from "path";
import { z } from "zod";
import { query, withTransaction } from "../config/db.js";
import { requireRole } from "../middleware/auth.js";
import { audit } from "../services/auditService.js";
import { asyncHandler } from "../middleware/asyncHandler.js";

const router = Router();
const upload = multer({
  dest: path.join(process.cwd(), "uploads", "receipts"),
  limits: { fileSize: 5 * 1024 * 1024 },
  fileFilter: (_req, file, cb) => {
    const allowed = [".pdf", ".jpg", ".jpeg", ".png"];
    cb(null, allowed.includes(path.extname(file.originalname).toLowerCase()));
  }
});

async function currentMember(userId) {
  const [member] = await query(
    `SELECT m.*, u.email, u.mobile_number AS mobileNumber
     FROM members m JOIN users u ON u.id = m.user_id
     WHERE m.user_id = :userId`,
    { userId }
  );
  return member;
}

router.get("/profile", requireRole("Member"), asyncHandler(async (req, res) => {
  const member = await currentMember(req.session.user.id);
  const [memberships, allocations, passes] = await Promise.all([
    query("SELECT * FROM memberships WHERE member_id = :memberId ORDER BY created_at DESC", { memberId: member.id }),
    query(
      `SELECT sa.*, s.name, s.start_time AS startTime, s.end_time AS endTime
       FROM slot_allocations sa JOIN slots s ON s.id = sa.slot_id
       WHERE sa.member_id = :memberId`,
      { memberId: member.id }
    ),
    query("SELECT * FROM qr_passes WHERE member_id = :memberId AND is_active = 1 ORDER BY created_at DESC LIMIT 1", { memberId: member.id })
  ]);
  res.json({ member, memberships, allocations, pass: passes[0] || null });
}));

router.post("/payments", requireRole("Member"), upload.single("receipt"), asyncHandler(async (req, res) => {
  const input = z.object({
    membershipType: z.enum(["Monthly", "Quarterly", "HalfYearly", "Annual"]),
    utrNumber: z.string().min(4).max(100),
    bankName: z.string().min(2).max(100),
    amountPaid: z.coerce.number().positive(),
    paymentDate: z.string()
  }).parse(req.body);

  if (!req.file) {
    return res.status(400).json({ message: "Receipt file is required." });
  }

  const member = await currentMember(req.session.user.id);
  const [existing] = await query("SELECT id FROM payments WHERE utr_number = :utrNumber", input);
  if (existing) {
    return res.status(409).json({ message: "This UTR / Transaction Number has already been submitted." });
  }

  await withTransaction(async (connection) => {
    const [membership] = await connection.execute(
      `INSERT INTO memberships (member_id, membership_type, status, created_at)
       VALUES (:memberId, :membershipType, 'Pending Approval', UTC_TIMESTAMP())`,
      { memberId: member.id, membershipType: input.membershipType }
    );
    await connection.execute(
      `INSERT INTO payments
       (membership_id, utr_number, bank_name, amount_paid, payment_date, receipt_path, status, created_at)
       VALUES (:membershipId, :utrNumber, :bankName, :amountPaid, :paymentDate, :receiptPath, 'Pending', UTC_TIMESTAMP())`,
      { ...input, membershipId: membership.insertId, receiptPath: `/uploads/receipts/${req.file.filename}` }
    );
  });

  await audit(req.session.user.id, "PAYMENT_SUBMITTED", req.ip, `UTR: ${input.utrNumber}, Plan: ${input.membershipType}`);
  res.status(201).json({ message: "Payment details submitted successfully. Gym staff will verify your payment manually." });
}));

router.post("/slots/:slotId", requireRole("Member"), asyncHandler(async (req, res) => {
  const slotId = Number(req.params.slotId);
  const member = await currentMember(req.session.user.id);

  const result = await withTransaction(async (connection) => {
    const [[slot]] = await connection.execute(
      `SELECT s.*,
        SUM(CASE WHEN sa.status = 'Allocated' THEN 1 ELSE 0 END) AS allocated,
        SUM(CASE WHEN sa.status = 'Waitlisted' THEN 1 ELSE 0 END) AS waitlisted
       FROM slots s LEFT JOIN slot_allocations sa ON sa.slot_id = s.id
       WHERE s.id = :slotId AND s.is_active = 1
       GROUP BY s.id FOR UPDATE`,
      { slotId }
    );
    if (!slot) {
      const error = new Error("Unavailable slot");
      error.statusCode = 404;
      error.publicMessage = "The requested slot is unavailable.";
      throw error;
    }

    const status = Number(slot.allocated || 0) < slot.capacity ? "Allocated" : "Waitlisted";
    if (status === "Waitlisted" && Number(slot.waitlisted || 0) >= slot.waitlist_capacity) {
      const error = new Error("Full slot");
      error.statusCode = 409;
      error.publicMessage = "This slot and its waitlist are full.";
      throw error;
    }

    await connection.execute("DELETE FROM slot_allocations WHERE member_id = :memberId", { memberId: member.id });
    await connection.execute(
      "INSERT INTO slot_allocations (member_id, slot_id, status, created_at) VALUES (:memberId, :slotId, :status, UTC_TIMESTAMP())",
      { memberId: member.id, slotId, status }
    );
    return status;
  });

  await audit(req.session.user.id, "SLOT_SELECTION", req.ip, `SlotId: ${slotId}, Status: ${result}`);
  res.json({ message: result === "Allocated" ? "Your gym slot has been allocated." : "The slot is full. You have been added to the waitlist.", status: result });
}));

export default router;
