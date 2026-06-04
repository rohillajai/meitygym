export function errorHandler(error, _req, res, _next) {
  console.error(error);
  res.status(error.statusCode || 500).json({
    message: error.publicMessage || "An unexpected error occurred. Please try again."
  });
}
