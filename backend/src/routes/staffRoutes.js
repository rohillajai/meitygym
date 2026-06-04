import { Router } from "express";
import { z } from "zod";
import { query, withTransaction } from "../config/db.js";
import { requireRole } from "../middleware/auth.js";
import { audit } from "../services/auditService.js";
import { sendEmail } from "../services/emailService.js";
import { saveQrPass } from "../services/qrService.js";
import { asyncHandler } from "../middleware/asyncHandler.js";

const router = Router();

router.get("/payments/pending", requireRole("Staff", "Admin"), asyncHandler(async (_req, res) => {
  const payments = await query(
    `SELECT ms.id AS membershipId, ms.membership_type AS membershipType, ms.status AS membershipStatus,
      p.id AS paymentId, p.utr_number AS utrNumber, p.bank_name AS bankName, p.amount_paid AS amountPaid,
      p.payment_date AS paymentDate, p.receipt_path AS receiptPath,
      m.employee_name AS employeeName, m.gym_number AS gymNumber, u.email
     FROM memberships ms
     JOIN members m ON m.id = ms.member_id
     JOIN users u ON u.id = m.user_id
     JOIN payments p ON p.membership_id = ms.id
     WHERE ms.status = 'Pending Approval' AND p.status = 'Pending'
     ORDER BY p.created_at`
  );
  res.json({ payments });
}));

router.post("/payments/:membershipId/approve", requireRole("Staff", "Admin"), asyncHandler(async (req, res) => {
  const membershipId = Number(req.params.membershipId);
  const { remarks } = z.object({ remarks: z.string().max(500).optional() }).parse(req.body);

  const result = await withTransaction(async (connection) => {
    const [[membership]] = await connection.execute(
      `SELECT ms.*, p.id AS paymentId, p.utr_number AS utrNumber, m.employee_name AS employeeName,
        m.gym_number AS gymNumber, m.id AS memberId, u.email
       FROM memberships ms
       JOIN payments p ON p.membership_id = ms.id
       JOIN members m ON m.id = ms.member_id
       JOIN users u ON u.id = m.user_id
       WHERE ms.id = :membershipId AND p.status = 'Pending'
       FOR UPDATE`,
      { membershipId }
    );

    if (!membership) {
      const error = new Error("Invalid membership application");
      error.statusCode = 404;
      error.publicMessage = "Invalid membership application or already processed.";
      throw error;
    }

    const startDate = new Date();
    const endDate = new Date(startDate);
    const monthMap = { Monthly: 1, Quarterly: 3, HalfYearly: 6, Annual: 12 };
    endDate.setMonth(endDate.getMonth() + (monthMap[membership.membership_type] || 1));

    await connection.execute("UPDATE payments SET status = 'Approved' WHERE id = :paymentId", { paymentId: membership.paymentId });
    await connection.execute(
      `UPDATE memberships SET status = 'Active', start_date = :startDate, end_date = :endDate WHERE id = :membershipId`,
      { membershipId, startDate: startDate.toISOString().slice(0, 10), endDate: endDate.toISOString().slice(0, 10) }
    );
    await connection.execute(
      `INSERT INTO payment_verifications (payment_id, verified_by_user_id, verification_date, remarks)
       VALUES (:paymentId, :staffUserId, UTC_TIMESTAMP(), :remarks)`,
      { paymentId: membership.paymentId, staffUserId: req.session.user.id, remarks: remarks || null }
    );

    const qrContent = `GYM:${membership.gymNumber}|NAME:${membership.employeeName}|PLAN:${membership.membership_type}|EXPIRY:${endDate.toISOString().slice(0, 10)}`;
    const qrImagePath = await saveQrPass(qrContent, `pass_${membership.gymNumber}_${membershipId}.png`);
    await connection.execute(
      `INSERT INTO qr_passes (member_id, membership_id, qr_content, qr_image_path, validity_date, is_active, created_at)
       VALUES (:memberId, :membershipId, :qrContent, :qrImagePath, :validityDate, 1, UTC_TIMESTAMP())`,
      { memberId: membership.memberId, membershipId, qrContent, qrImagePath, validityDate: endDate.toISOString().slice(0, 10) }
    );

    return membership;
  });

  await audit(req.session.user.id, "PAYMENT_APPROVED", req.ip, `MembershipId: ${membershipId}, UTR: ${result.utrNumber}`);
  await sendEmail(result.email, "GMS Membership Approved", `<p>Your membership plan <b>${result.membership_type}</b> has been approved.</p>`);
  res.json({ message: `Membership application for ${result.employeeName} has been approved.` });
}));

router.post("/payments/:membershipId/reject", requireRole("Staff", "Admin"), asyncHandler(async (req, res) => {
  const membershipId = Number(req.params.membershipId);
  const { remarks } = z.object({ remarks: z.string().min(3).max(500) }).parse(req.body);

  const result = await withTransaction(async (connection) => {
    const [[membership]] = await connection.execute(
      `SELECT ms.*, p.id AS paymentId, p.utr_number AS utrNumber, m.employee_name AS employeeName, u.email
       FROM memberships ms
       JOIN payments p ON p.membership_id = ms.id
       JOIN members m ON m.id = ms.member_id
       JOIN users u ON u.id = m.user_id
       WHERE ms.id = :membershipId AND p.status = 'Pending'
       FOR UPDATE`,
      { membershipId }
    );

    if (!membership) {
      const error = new Error("Invalid membership application");
      error.statusCode = 404;
      error.publicMessage = "Invalid membership application or already processed.";
      throw error;
    }

    await connection.execute("UPDATE payments SET status = 'Rejected' WHERE id = :paymentId", { paymentId: membership.paymentId });
    await connection.execute("UPDATE memberships SET status = 'Suspended' WHERE id = :membershipId", { membershipId });
    await connection.execute(
      `INSERT INTO payment_verifications (payment_id, verified_by_user_id, verification_date, remarks)
       VALUES (:paymentId, :staffUserId, UTC_TIMESTAMP(), :remarks)`,
      { paymentId: membership.paymentId, staffUserId: req.session.user.id, remarks }
    );
    return membership;
  });

  await audit(req.session.user.id, "PAYMENT_REJECTED", req.ip, `MembershipId: ${membershipId}, UTR: ${result.utrNumber}, Reason: ${remarks}`);
  await sendEmail(result.email, "GMS Membership Application Rejected", `<p>Your payment details were rejected due to: <b>${remarks}</b>.</p>`);
  res.json({ message: `Membership application for ${result.employeeName} has been rejected.` });
}));

router.get("/slots", requireRole("Staff", "Admin", "Member"), asyncHandler(async (_req, res) => {
  const slots = await query(
    `SELECT s.id, s.name, s.start_time AS startTime, s.end_time AS endTime, s.capacity,
      s.waitlist_capacity AS waitlistCapacity, s.is_active AS isActive,
      SUM(CASE WHEN sa.status = 'Allocated' THEN 1 ELSE 0 END) AS allocated,
      SUM(CASE WHEN sa.status = 'Waitlisted' THEN 1 ELSE 0 END) AS waitlisted
     FROM slots s
     LEFT JOIN slot_allocations sa ON sa.slot_id = s.id
     GROUP BY s.id
     ORDER BY s.start_time`
  );
  res.json({ slots });
}));

router.post("/slots", requireRole("Staff", "Admin"), asyncHandler(async (req, res) => {
  const input = z.object({
    id: z.number().optional(),
    name: z.string().min(2).max(50),
    startTime: z.string(),
    endTime: z.string(),
    capacity: z.number().int().positive(),
    waitlistCapacity: z.number().int().min(0),
    isActive: z.boolean()
  }).parse(req.body);

  if (input.id) {
    await query(
      `UPDATE slots SET name = :name, start_time = :startTime, end_time = :endTime,
       capacity = :capacity, waitlist_capacity = :waitlistCapacity, is_active = :isActive
       WHERE id = :id`,
      input
    );
  } else {
    await query(
      `INSERT INTO slots (name, start_time, end_time, capacity, waitlist_capacity, is_active)
       VALUES (:name, :startTime, :endTime, :capacity, :waitlistCapacity, :isActive)`,
      input
    );
  }

  await audit(req.session.user.id, "SLOT_SAVED", req.ip, `Slot: ${input.name}`);
  res.json({ message: "Slot configuration saved." });
}));

export default router;
