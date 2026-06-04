import crypto from "crypto";

const ITERATIONS = 100000;
const KEY_LENGTH = 32;
const DIGEST = "sha256";

export async function hashPassword(password) {
  const saltBytes = crypto.randomBytes(16);
  const hashBytes = await pbkdf2(password, saltBytes);
  return {
    hash: hashBytes.toString("base64"),
    salt: saltBytes.toString("base64")
  };
}

export async function verifyPassword(password, passwordHash, salt) {
  if (!salt) {
    return false;
  }

  const saltBytes = Buffer.from(salt, "base64");
  const expectedHash = Buffer.from(passwordHash, "base64");
  const actualHash = await pbkdf2(password, saltBytes);
  return expectedHash.length === actualHash.length && crypto.timingSafeEqual(expectedHash, actualHash);
}

function pbkdf2(password, saltBytes) {
  return new Promise((resolve, reject) => {
    crypto.pbkdf2(password, saltBytes, ITERATIONS, KEY_LENGTH, DIGEST, (error, derivedKey) => {
      if (error) reject(error);
      else resolve(derivedKey);
    });
  });
}
