import { Router } from "express";
import { z } from "zod";
import { env } from "../config/env.js";
import { query, withTransaction } from "../config/db.js";
import { audit } from "../services/auditService.js";
import { sendEmail } from "../services/emailService.js";
import { hashPassword, verifyPassword } from "../utils/password.js";
import { asyncHandler } from "../middleware/asyncHandler.js";

const router = Router();

const loginSchema = z.object({
  employeeCode: z.string().min(3).max(50),
  password: z.string().min(8),
  rememberMe: z.boolean().optional()
});

const registerSchema = z.object({
  employeeCode: z.string().min(3).max(50),
  employeeName: z.string().min(2).max(100),
  email: z.string().email().max(100),
  mobileNumber: z.string().min(10).max(15),
  password: z.string().min(8),
  designation: z.string().min(2).max(100),
  ministryDepartment: z.string().min(2).max(100),
  division: z.string().min(2).max(100),
  address: z.string().min(5),
  gender: z.string().min(1).max(10),
  dateOfBirth: z.string(),
  emergencyContactName: z.string().min(2).max(100),
  emergencyContactPhone: z.string().min(10).max(15),
  consentAccepted: z.literal(true)
});

function otp() {
  return env.otpFixedCode || String(Math.floor(100000 + Math.random() * 900000));
}

async function createSession(req, user, rememberMe = false) {
  req.session.cookie.maxAge = rememberMe ? 7 * 24 * 60 * 60 * 1000 : 20 * 60 * 1000;
  req.session.user = {
    id: user.id,
    employeeCode: user.employee_code,
    email: user.email,
    role: user.role_name
  };
}

router.get("/me", (req, res) => {
  res.json({ user: req.session.user || null });
});

router.post("/login", asyncHandler(async (req, res) => {
  const input = loginSchema.parse(req.body);
  const [user] = await query(
    `SELECT u.*, r.name AS role_name
     FROM users u
     JOIN roles r ON r.id = u.role_id
     WHERE u.employee_code = :employeeCode`,
    { employeeCode: input.employeeCode }
  );

  if (!user || !(await verifyPassword(input.password, user.password_hash, user.salt))) {
    await audit(null, "FAILED_LOGIN", req.ip, `EmployeeCode: ${input.employeeCode}`);
    return res.status(401).json({ message: "Invalid Employee Code or Password." });
  }

  if (!user.is_active) {
    return res.status(403).json({ message: "Your account has been deactivated. Please contact support." });
  }

  if (!user.is_email_verified) {
    const code = otp();
    await query(
      `UPDATE users SET otp_code = :code, otp_expiry = DATE_ADD(UTC_TIMESTAMP(), INTERVAL 15 MINUTE)
       WHERE id = :id`,
      { code, id: user.id }
    );
    await sendEmail(user.email, "GMS Account Verification - OTP", `<p>Your OTP is <b>${code}</b>. It is valid for 15 minutes.</p>`);
    return res.status(202).json({ message: "Please verify your email address.", employeeCode: user.employee_code });
  }

  await createSession(req, user, input.rememberMe);
  await audit(user.id, "USER_LOGIN", req.ip);
  res.json({ user: req.session.user });
}));

router.post("/verify-otp", asyncHandler(async (req, res) => {
  const input = z.object({ employeeCode: z.string(), otpCode: z.string().length(6) }).parse(req.body);
  const [user] = await query(
    `SELECT * FROM users
     WHERE employee_code = :employeeCode AND otp_code = :otpCode AND otp_expiry > UTC_TIMESTAMP()`,
    input
  );
  if (!user) {
    return res.status(400).json({ message: "Invalid or expired OTP." });
  }
  await query("UPDATE users SET is_email_verified = 1, otp_code = NULL, otp_expiry = NULL WHERE id = :id", { id: user.id });
  await audit(user.id, "EMAIL_VERIFICATION_SUCCESS", req.ip);
  res.json({ message: "Email verified successfully. You can now sign in." });
}));

router.post("/register", asyncHandler(async (req, res) => {
  const input = registerSchema.parse(req.body);
  const password = await hashPassword(input.password);
  const code = otp();

  const result = await withTransaction(async (connection) => {
    const [[memberRole]] = await connection.execute("SELECT id FROM roles WHERE name = 'Member'");
    const [[existing]] = await connection.execute(
      "SELECT id FROM users WHERE employee_code = :employeeCode OR email = :email",
      { employeeCode: input.employeeCode, email: input.email }
    );
    if (existing) {
      const error = new Error("Duplicate user");
      error.statusCode = 409;
      error.publicMessage = "Employee Code or Email is already registered.";
      throw error;
    }

    const [userInsert] = await connection.execute(
      `INSERT INTO users
       (employee_code, email, password_hash, salt, mobile_number, role_id, is_active, is_email_verified, otp_code, otp_expiry, created_at)
       VALUES (:employeeCode, :email, :passwordHash, :salt, :mobileNumber, :roleId, 1, 0, :code, DATE_ADD(UTC_TIMESTAMP(), INTERVAL 15 MINUTE), UTC_TIMESTAMP())`,
      { ...input, passwordHash: password.hash, salt: password.salt, roleId: memberRole.id, code }
    );

    const yearPrefix = `GYM-${new Date().getUTCFullYear()}-`;
    const [[sequenceRow]] = await connection.execute(
      "SELECT COUNT(*) + 1 AS next_sequence FROM members WHERE gym_number LIKE :prefix",
      { prefix: `${yearPrefix}%` }
    );
    const gymNumber = `${yearPrefix}${String(sequenceRow.next_sequence).padStart(5, "0")}`;

    await connection.execute(
      `INSERT INTO members
       (user_id, gym_number, employee_name, designation, ministry_department, division, address, gender, date_of_birth,
        emergency_contact_name, emergency_contact_phone, photograph_path, government_id_path, medical_certificate_path, created_at)
       VALUES (:userId, :gymNumber, :employeeName, :designation, :ministryDepartment, :division, :address, :gender, :dateOfBirth,
        :emergencyContactName, :emergencyContactPhone, '', '', '', UTC_TIMESTAMP())`,
      { ...input, userId: userInsert.insertId, gymNumber }
    );
    return { userId: userInsert.insertId, gymNumber };
  });

  await sendEmail(input.email, "GMS Account Verification - OTP", `<p>Your OTP is <b>${code}</b>. It is valid for 15 minutes.</p>`);
  await audit(result.userId, "USER_REGISTERED", req.ip, `GymNumber: ${result.gymNumber}`);
  res.status(201).json({ message: "Registration submitted. Verify your email OTP to continue.", employeeCode: input.employeeCode });
}));

router.post("/logout", asyncHandler(async (req, res) => {
  const user = req.session.user;
  if (user) {
    await audit(user.id, "USER_LOGOUT", req.ip);
  }
  req.session.destroy(() => res.json({ message: "Signed out successfully." }));
}));

export default router;
