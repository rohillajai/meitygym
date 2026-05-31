using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("payment_verifications")]
    public class PaymentVerification
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("payment_id")]
        public int PaymentId { get; set; }

        [ForeignKey("PaymentId")]
        public Payment Payment { get; set; } = null!;

        [Required]
        [Column("verified_by_user_id")]
        public int VerifiedByUserId { get; set; }

        [ForeignKey("VerifiedByUserId")]
        public User VerifiedByUser { get; set; } = null!;

        [Required]
        [Column("verification_date")]
        public DateTime VerificationDate { get; set; } = DateTime.UtcNow;

        [Column("remarks")]
        public string? Remarks { get; set; }
    }
}
