// Wraps an async route handler so that any thrown error (validation, DB, etc.)
// is forwarded to Express's error handler instead of becoming an unhandled
// promise rejection that crashes the server.
export const asyncHandler = (fn) => (req, res, next) =>
  Promise.resolve(fn(req, res, next)).catch(next);
