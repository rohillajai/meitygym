using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("attendance")]
    public class Attendance
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("member_id")]
        public int MemberId { get; set; }

        [ForeignKey("MemberId")]
        public Member Member { get; set; } = null!;

        [Required]
        [Column("slot_id")]
        public int SlotId { get; set; }

        [ForeignKey("SlotId")]
        public Slot Slot { get; set; } = null!;

        [Required]
        [Column("attendance_date")]
        public DateTime AttendanceDate { get; set; } = DateTime.UtcNow.Date;

        [Required]
        [Column("entry_time")]
        public DateTime EntryTime { get; set; } = DateTime.UtcNow;

        [Column("exit_time")]
        public DateTime? ExitTime { get; set; }

        [Required]
        [Column("scanned_by_user_id")]
        public int ScannedByUserId { get; set; }

        [ForeignKey("ScannedByUserId")]
        public User ScannedByUser { get; set; } = null!;
    }
}
