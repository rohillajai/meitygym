import { ZodError } from "zod";

export function errorHandler(error, _req, res, _next) {
  // Validation failures are client errors, not server crashes.
  if (error instanceof ZodError) {
    return res.status(400).json({
      message: "Validation failed. Please check the submitted fields.",
      issues: error.issues.map((issue) => ({
        field: issue.path.join("."),
        message: issue.message
      }))
    });
  }

  // Multer rejects oversized/invalid uploads with a code-bearing error.
  if (error && error.name === "MulterError") {
    return res.status(400).json({ message: `File upload error: ${error.message}` });
  }

  console.error(error);
  res.status(error.statusCode || 500).json({
    message: error.publicMessage || "An unexpected error occurred. Please try again."
  });
}
