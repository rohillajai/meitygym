import nodemailer from "nodemailer";
import { env } from "../config/env.js";

const transport = nodemailer.createTransport({
  host: env.smtp.host,
  port: env.smtp.port,
  secure: env.smtp.secure,
  auth: env.smtp.user ? { user: env.smtp.user, pass: env.smtp.password } : undefined
});

export async function sendEmail(to, subject, html) {
  if (env.nodeEnv === "development" && !env.smtp.user) {
    console.info("[email skipped]", { to, subject });
    return;
  }

  await transport.sendMail({
    from: `"${env.smtp.senderName}" <${env.smtp.senderEmail}>`,
    to,
    subject,
    html
  });
}
