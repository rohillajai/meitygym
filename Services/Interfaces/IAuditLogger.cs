namespace GoIGymMS.Services.Interfaces
{
    public interface IAuditLogger
    {
        Task LogAsync(int? userId, string action, string ipAddress, string? details = null);
    }
}
