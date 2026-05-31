using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("payments")]
    public class Payment
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("membership_id")]
        public int MembershipId { get; set; }

        [ForeignKey("MembershipId")]
        public Membership Membership { get; set; } = null!;

        [Required]
        [StringLength(100)]
        [Column("utr_number")]
        public string UtrNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("bank_name")]
        public string BankName { get; set; } = string.Empty;

        [Required]
        [Column("amount_paid")]
        public decimal AmountPaid { get; set; }

        [Required]
        [Column("payment_date")]
        public DateTime PaymentDate { get; set; }

        [Required]
        [StringLength(255)]
        [Column("receipt_path")]
        public string ReceiptPath { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        [Column("status")]
        public string Status { get; set; } = "Pending"; // 'Pending', 'Approved', 'Rejected'

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public PaymentVerification? Verification { get; set; }
    }
}
