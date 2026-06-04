import express from "express";
import session from "express-session";
import MySQLStoreFactory from "express-mysql-session";
import cors from "cors";
import helmet from "helmet";
import compression from "compression";
import rateLimit from "express-rate-limit";
import path from "path";
import fs from "fs";
import { env } from "./config/env.js";
import { pool } from "./config/db.js";
import { migrate, seed } from "./seed.js";
import authRoutes from "./routes/authRoutes.js";
import dashboardRoutes from "./routes/dashboardRoutes.js";
import memberRoutes from "./routes/memberRoutes.js";
import staffRoutes from "./routes/staffRoutes.js";
import { errorHandler } from "./middleware/errorHandler.js";

const MySQLStore = MySQLStoreFactory(session);
const app = express();

for (const folder of ["uploads/receipts", "uploads/qrcodes"]) {
  fs.mkdirSync(path.join(process.cwd(), folder), { recursive: true });
}

app.disable("x-powered-by");
app.use(helmet({
  contentSecurityPolicy: env.nodeEnv === "production" ? undefined : false
}));
app.use(compression());
app.use(cors({ origin: env.frontendOrigin, credentials: true }));
app.use(express.json({ limit: "1mb" }));
app.use(express.urlencoded({ extended: true }));
app.use(rateLimit({ windowMs: 15 * 60 * 1000, limit: 300 }));
app.use("/uploads", express.static(path.join(process.cwd(), "uploads")));

app.use(session({
  name: "gms.sid",
  secret: env.sessionSecret,
  store: new MySQLStore({}, pool),
  resave: false,
  saveUninitialized: false,
  cookie: {
    httpOnly: true,
    sameSite: "strict",
    secure: env.nodeEnv === "production",
    maxAge: 20 * 60 * 1000
  }
}));

app.get("/api/health", (_req, res) => res.json({ status: "ok", service: "GoI Gym Management API" }));
app.use("/api/auth", authRoutes);
app.use("/api/dashboard", dashboardRoutes);
app.use("/api/member", memberRoutes);
app.use("/api/staff", staffRoutes);

// Serve the built React frontend when present (single-container/production deploy).
// In local dev the Vite server handles the UI, so this block is simply skipped.
const distDir = path.join(process.cwd(), "..", "frontend", "dist");
if (fs.existsSync(distDir)) {
  app.use(express.static(distDir));
  app.get(/^\/(?!api\/|uploads\/).*/, (_req, res) => {
    res.sendFile(path.join(distDir, "index.html"));
  });
}

app.use(errorHandler);

await migrate();
await seed();

app.listen(env.port, () => {
  console.log(`Node.js API listening on http://localhost:${env.port}`);
});
