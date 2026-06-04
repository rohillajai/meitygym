import fs from "fs/promises";
import path from "path";
import { pool, query } from "./config/db.js";
import { env } from "./config/env.js";
import { hashPassword } from "./utils/password.js";

export async function migrate() {
  const sql = await fs.readFile(path.join(process.cwd(), "src", "schema.sql"), "utf8");
  for (const statement of sql.split(";").map((part) => part.trim()).filter(Boolean)) {
    await pool.query(statement);
  }
}

export async function seed() {
  await query(
    `INSERT IGNORE INTO roles (name, description) VALUES
     ('Admin', 'System Administrator with full privileges'),
     ('Staff', 'Gym Staff for payment verification and attendance monitoring'),
     ('Member', 'Government Employees registered for the gym')`
  );

  await query(
    `INSERT IGNORE INTO slots (id, name, start_time, end_time, capacity, waitlist_capacity, is_active) VALUES
     (1, 'Morning', '07:00:00', '09:00:00', 50, 10, 1),
     (2, 'Lunch', '13:00:00', '14:00:00', 50, 10, 1),
     (3, 'Evening', '17:30:00', '20:00:00', 50, 10, 1)`
  );

  await seedUser("ADMIN001", "admin@gms.gov.in", "9999999999", "Admin", env.seed.adminPassword);
  await seedUser("STAFF001", "staff@gms.gov.in", "9999999998", "Staff", env.seed.staffPassword);
  await seedUser("MEMBER001", "member@gms.gov.in", "9999999997", "Member", env.seed.memberPassword, true);
}

async function seedUser(employeeCode, email, mobileNumber, roleName, password, createMember = false) {
  if (!password) return;

  const [existing] = await query("SELECT id FROM users WHERE employee_code = :employeeCode", { employeeCode });
  if (existing) return;

  const [role] = await query("SELECT id FROM roles WHERE name = :roleName", { roleName });
  const hashed = await hashPassword(password);
  const result = await query(
    `INSERT INTO users (employee_code, email, password_hash, salt, mobile_number, role_id, is_active, is_email_verified, created_at)
     VALUES (:employeeCode, :email, :passwordHash, :salt, :mobileNumber, :roleId, 1, 1, UTC_TIMESTAMP())`,
    { employeeCode, email, passwordHash: hashed.hash, salt: hashed.salt, mobileNumber, roleId: role.id }
  );

  if (createMember) {
    const yearPrefix = `GYM-${new Date().getUTCFullYear()}-`;
    await query(
      `INSERT INTO members
       (user_id, gym_number, employee_name, designation, ministry_department, division, address, gender, date_of_birth,
        emergency_contact_name, emergency_contact_phone, photograph_path, government_id_path, medical_certificate_path, created_at)
       VALUES (:userId, :gymNumber, 'Demo Member', 'Section Officer', 'MeitY', 'Digital Services', 'New Delhi', 'Other', '1990-01-01',
        'Emergency Contact', '9999999996', '', '', '', UTC_TIMESTAMP())`,
      { userId: result.insertId, gymNumber: `${yearPrefix}00001` }
    );
  }
}
