using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("slots")]
    public class Slot
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Column("name")]
        public string Name { get; set; } = string.Empty; // e.g. Morning, Lunch, Evening

        [Required]
        [Column("start_time", TypeName = "time")]
        public TimeSpan StartTime { get; set; }

        [Required]
        [Column("end_time", TypeName = "time")]
        public TimeSpan EndTime { get; set; }

        [Required]
        [Column("capacity")]
        public int Capacity { get; set; }

        [Required]
        [Column("waitlist_capacity")]
        public int WaitlistCapacity { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        public ICollection<SlotAllocation> SlotAllocations { get; set; } = new List<SlotAllocation>();
        public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    }
}
