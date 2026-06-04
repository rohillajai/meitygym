import { query } from "../config/db.js";

export async function audit(userId, action, ipAddress, details = null) {
  try {
    await query(
      `INSERT INTO audit_logs (user_id, action, ip_address, details, created_at)
       VALUES (:userId, :action, :ipAddress, :details, UTC_TIMESTAMP())`,
      { userId, action, ipAddress, details }
    );
  } catch (error) {
    // Audit logging must never break the request flow it is observing.
    console.error("Failed to write audit log:", error.message);
  }
}
