namespace GoIGymMS.Services.Interfaces
{
    public interface IQrCodeGenerator
    {
        /// <summary>
        /// Generates a QR code PNG image for the given content and saves it to wwwroot/uploads/qrpasses/.
        /// Returns the relative web path to the saved file.
        /// </summary>
        Task<string> GenerateAndSaveQrCodeAsync(string content, string fileName);

        /// <summary>
        /// Generates a QR code as a Base64-encoded PNG string (for embedding in PDFs/HTML).
        /// </summary>
        string GenerateQrCodeBase64(string content);
    }
}
