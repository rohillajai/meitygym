using GoIGymMS.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class SlotManagementViewModel
    {
        public List<SlotOccupancyViewModel> Slots { get; set; } = new();
    }

    public class SlotOccupancyViewModel
    {
        public Slot Slot { get; set; } = null!;
        public int AllocatedCount { get; set; }
        public int WaitlistedCount { get; set; }
    }

    public class SlotEditViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Range(1, 10000)]
        public int Capacity { get; set; }

        [Range(0, 10000)]
        public int WaitlistCapacity { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
