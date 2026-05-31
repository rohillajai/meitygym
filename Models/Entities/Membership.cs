using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("memberships")]
    public class Membership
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
        [StringLength(20)]
        [Column("membership_type")]
        public string MembershipType { get; set; } = string.Empty; // 'Monthly', 'Quarterly', 'HalfYearly', 'Annual'

        [Column("start_date")]
        public DateTime? StartDate { get; set; }

        [Column("end_date")]
        public DateTime? EndDate { get; set; }

        [Required]
        [StringLength(20)]
        [Column("status")]
        public string Status { get; set; } = "Pending Approval"; // 'Pending Approval', 'Active', 'Expired', 'Suspended'

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Payment? Payment { get; set; }
        public QrPass? QrPass { get; set; }
    }
}
