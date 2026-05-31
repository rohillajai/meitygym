using System.Net;
using System.Net.Mail;
using GoIGymMS.Services.Interfaces;

namespace GoIGymMS.Services.Implementations
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSender> _logger;
        private readonly IWebHostEnvironment _env;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _logger = logger;
            _env = env;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            var host = _configuration["Smtp:Host"];
            var portStr = _configuration["Smtp:Port"];
            var username = _configuration["Smtp:Username"];
            var password = _configuration["Smtp:Password"];
            var enableSslStr = _configuration["Smtp:EnableSsl"];
            var senderEmail = _configuration["Smtp:SenderEmail"] ?? "noreply@gms.gov.in";
            var senderName = _configuration["Smtp:SenderName"] ?? "GoI Gym Management";

            int.TryParse(portStr, out int port);
            bool.TryParse(enableSslStr, out bool enableSsl);
            port = port == 0 ? 587 : port;

            _logger.LogInformation("SMTP Sending to: {To}, Subject: {Subject}", to, subject);

            try
            {
                var logDirectory = Path.Combine(_env.WebRootPath, "uploads", "email_logs");
                if (!Directory.Exists(logDirectory))
                {
                    Directory.CreateDirectory(logDirectory);
                }
                var logFile = Path.Combine(logDirectory, $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString()[..6]}.txt");
                var logContent = $"To: {to}\nSubject: {subject}\nBody:\n{body}\n";
                await File.WriteAllTextAsync(logFile, logContent);
            }
            catch (Exception logEx)
            {
                _logger.LogError(logEx, "Failed to log email copy locally.");
            }

            if (string.IsNullOrWhiteSpace(host) || host == "localhost")
            {
                _logger.LogWarning("SMTP Host is set to localhost or empty. Email sending simulated via local file log.");
                return;
            }

            try
            {
                using var mailMessage = new MailMessage();
                mailMessage.From = new MailAddress(senderEmail, senderName);
                mailMessage.To.Add(new MailAddress(to));
                mailMessage.Subject = subject;
                mailMessage.Body = body;
                mailMessage.IsBodyHtml = true;

                using var smtpClient = new SmtpClient(host, port);
                smtpClient.UseDefaultCredentials = false;
                smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                smtpClient.Timeout = _configuration.GetValue<int>("Smtp:TimeoutMilliseconds", 10000);
                if (!string.IsNullOrEmpty(username))
                {
                    smtpClient.Credentials = new NetworkCredential(username, password);
                }
                smtpClient.EnableSsl = enableSsl;

                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation("Email sent successfully to {To}", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To} via SMTP host {Host}", to, host);
            }
        }
    }
}
