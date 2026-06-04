import path from "path";
import QRCode from "qrcode";

export async function saveQrPass(content, fileName) {
  const relativePath = `/uploads/qrcodes/${fileName}`;
  const absolutePath = path.join(process.cwd(), relativePath);
  await QRCode.toFile(absolutePath, content, { errorCorrectionLevel: "M", margin: 2 });
  return relativePath;
}
