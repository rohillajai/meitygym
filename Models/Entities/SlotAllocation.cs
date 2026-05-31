using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("slot_allocations")]
    public class SlotAllocation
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
        [Column("allocation_date")]
        public DateTime AllocationDate { get; set; } = DateTime.UtcNow.Date;

        [Required]
        [StringLength(20)]
        [Column("status")]
        public string Status { get; set; } = "Allocated"; // 'Allocated', 'Waitlisted'

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
