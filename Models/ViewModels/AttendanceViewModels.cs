using GoIGymMS.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class GuardScanViewModel
    {
        [Required]
        [Display(Name = "QR Pass Content")]
        public string QrContent { get; set; } = string.Empty;

        public AttendanceScanResultViewModel? Result { get; set; }
        public List<Attendance> RecentAttendances { get; set; } = new();
    }

    public class AttendanceScanResultViewModel
    {
        public bool IsAllowed { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? MemberName { get; set; }
        public string? GymNumber { get; set; }
        public string? SlotName { get; set; }
        public string? Action { get; set; }
    }
}
