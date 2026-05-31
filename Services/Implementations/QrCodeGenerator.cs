using QRCoder;
using GoIGymMS.Services.Interfaces;

namespace GoIGymMS.Services.Implementations
{
    public class QrCodeGeneratorService : IQrCodeGenerator
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<QrCodeGeneratorService> _logger;

        public QrCodeGeneratorService(IWebHostEnvironment env, ILogger<QrCodeGeneratorService> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<string> GenerateAndSaveQrCodeAsync(string content, string fileName)
        {
            var qrGenerator = new QRCoder.QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(content, QRCoder.QRCodeGenerator.ECCLevel.Q);
            var pngQrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = pngQrCode.GetGraphic(10);

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "qrpasses");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var filePath = Path.Combine(uploadsFolder, fileName);
            await File.WriteAllBytesAsync(filePath, qrCodeBytes);

            _logger.LogInformation("QR Code saved to: {Path}", filePath);
            return $"/uploads/qrpasses/{fileName}";
        }

        public string GenerateQrCodeBase64(string content)
        {
            var qrGenerator = new QRCoder.QRCodeGenerator();
            var qrCodeData = qrGenerator.CreateQrCode(content, QRCoder.QRCodeGenerator.ECCLevel.Q);
            var pngQrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = pngQrCode.GetGraphic(10);

            return Convert.ToBase64String(qrCodeBytes);
        }
    }
}
