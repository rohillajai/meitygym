using GoIGymMS.Data;
using Microsoft.EntityFrameworkCore;

namespace GoIGymMS.Services.Implementations
{
    public class MembershipExpiryService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MembershipExpiryService> _logger;

        public MembershipExpiryService(IServiceProvider serviceProvider, ILogger<MembershipExpiryService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await ProcessExpiriesAsync(stoppingToken);
            using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessExpiriesAsync(stoppingToken);
            }
        }

        private async Task ProcessExpiriesAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var today = DateTime.UtcNow.Date;
                var expired = await context.Memberships
                    .Include(m => m.QrPass)
                    .Where(m => m.Status == "Active" && m.EndDate < today)
                    .ToListAsync(cancellationToken);

                foreach (var membership in expired)
                {
                    membership.Status = "Expired";
                    if (membership.QrPass != null)
                    {
                        membership.QrPass.IsActive = false;
                    }
                }

                if (expired.Count > 0)
                {
                    await context.SaveChangesAsync(cancellationToken);
                    _logger.LogInformation("Expired {Count} memberships.", expired.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Membership expiry processing failed.");
            }
        }
    }
}
