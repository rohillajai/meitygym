using GoIGymMS.Data;
using GoIGymMS.Models.Entities;
using GoIGymMS.Services.Interfaces;

namespace GoIGymMS.Services.Implementations
{
    public class AuditLogger : IAuditLogger
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<AuditLogger> _logger;

        public AuditLogger(IServiceProvider serviceProvider, ILogger<AuditLogger> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task LogAsync(int? userId, string action, string ipAddress, string? details = null)
        {
            _logger.LogInformation("Audit Log: User={UserId}, Action={Action}, IP={IP}, Details={Details}", 
                userId, action, ipAddress, details);

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                var log = new AuditLog
                {
                    UserId = userId,
                    Action = action,
                    IpAddress = ipAddress,
                    Details = details,
                    Timestamp = DateTime.UtcNow
                };

                context.AuditLogs.Add(log);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write audit log to database.");
            }
        }
    }
}
