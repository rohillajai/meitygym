import { Router } from "express";
import { query } from "../config/db.js";
import { requireAuth } from "../middleware/auth.js";
import { asyncHandler } from "../middleware/asyncHandler.js";

const router = Router();

router.get("/summary", requireAuth, asyncHandler(async (_req, res) => {
  const [[totals], slots, payments] = await Promise.all([
    query(
      `SELECT
        (SELECT COUNT(*) FROM members) AS totalMembers,
        (SELECT COUNT(*) FROM memberships WHERE status = 'Active') AS activeMemberships,
        (SELECT COALESCE(SUM(amount_paid), 0) FROM payments WHERE status = 'Approved' AND payment_date >= DATE_SUB(UTC_DATE(), INTERVAL 30 DAY)) AS monthlyCollections,
        (SELECT COUNT(*) FROM attendances WHERE attendance_date = UTC_DATE()) AS todayAttendance`
    ),
    query(
      `SELECT s.id, s.name, s.start_time AS startTime, s.end_time AS endTime, s.capacity,
        SUM(CASE WHEN sa.status = 'Allocated' THEN 1 ELSE 0 END) AS allocated,
        SUM(CASE WHEN sa.status = 'Waitlisted' THEN 1 ELSE 0 END) AS waitlisted
       FROM slots s
       LEFT JOIN slot_allocations sa ON sa.slot_id = s.id
       GROUP BY s.id
       ORDER BY s.start_time`
    ),
    query(
      `SELECT p.id, p.utr_number AS utrNumber, p.amount_paid AS amountPaid, p.status, m.membership_type AS membershipType,
        me.employee_name AS employeeName
       FROM payments p
       JOIN memberships m ON m.id = p.membership_id
       JOIN members me ON me.id = m.member_id
       ORDER BY p.created_at DESC
       LIMIT 5`
    )
  ]);

  res.json({ totals, slots, recentPayments: payments });
}));

export default router;
