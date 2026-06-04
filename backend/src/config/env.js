import dotenv from "dotenv";

dotenv.config();

export const env = {
  nodeEnv: process.env.NODE_ENV || "development",
  port: Number(process.env.PORT || 4000),
  frontendOrigin: process.env.FRONTEND_ORIGIN || "http://localhost:5173",
  sessionSecret: process.env.SESSION_SECRET || "development-only-session-secret",
  db: {
    host: process.env.DB_HOST || "127.0.0.1",
    port: Number(process.env.DB_PORT || 3306),
    database: process.env.DB_NAME || "goi_gym_db",
    user: process.env.DB_USER || "root",
    password: process.env.DB_PASSWORD || ""
  },
  seed: {
    adminPassword: process.env.SEED_ADMIN_PASSWORD || "",
    staffPassword: process.env.SEED_STAFF_PASSWORD || "",
    memberPassword: process.env.SEED_MEMBER_PASSWORD || ""
  },
  otpFixedCode: process.env.OTP_FIXED_CODE || "",
  smtp: {
    host: process.env.SMTP_HOST || "relay-hosting.secureserver.net",
    port: Number(process.env.SMTP_PORT || 25),
    user: process.env.SMTP_USER || "",
    password: process.env.SMTP_PASSWORD || "",
    secure: process.env.SMTP_SECURE === "true",
    senderEmail: process.env.SMTP_SENDER_EMAIL || "noreply@gms.gov.in",
    senderName: process.env.SMTP_SENDER_NAME || "GoI Gym Management System"
  }
};
