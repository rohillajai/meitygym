using GoIGymMS.Models.Entities;

namespace GoIGymMS.Models.ViewModels
{
    public class ReportsViewModel
    {
        public string ReportType { get; set; } = "collections";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<Payment> Payments { get; set; } = new();
        public List<Membership> Memberships { get; set; } = new();
        public List<SlotOccupancyViewModel> Slots { get; set; } = new();
        public List<Attendance> Attendances { get; set; } = new();
        public List<AuditLog> AuditLogs { get; set; } = new();
    }
}
