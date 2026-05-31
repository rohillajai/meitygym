using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("qr_passes")]
    public class QrPass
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
        [Column("membership_id")]
        public int MembershipId { get; set; }

        [ForeignKey("MembershipId")]
        public Membership Membership { get; set; } = null!;

        [Required]
        [Column("qr_content")]
        public string QrContent { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        [Column("qr_image_path")]
        public string QrImagePath { get; set; } = string.Empty;

        [Required]
        [Column("validity_date")]
        public DateTime ValidityDate { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
