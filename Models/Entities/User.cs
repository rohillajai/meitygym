using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("users")]
    public class User
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Column("employee_code")]
        public string EmployeeCode { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Column("email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        [Column("password_hash")]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("salt")]
        public string Salt { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        [Column("mobile_number")]
        public string MobileNumber { get; set; } = string.Empty;

        [Required]
        [Column("role_id")]
        public int RoleId { get; set; }

        [ForeignKey("RoleId")]
        public Role Role { get; set; } = null!;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("is_email_verified")]
        public bool IsEmailVerified { get; set; } = false;

        [StringLength(100)]
        [Column("email_verification_token")]
        public string? EmailVerificationToken { get; set; }

        [StringLength(6)]
        [Column("otp_code")]
        public string? OtpCode { get; set; }

        [Column("otp_expiry")]
        public DateTime? OtpExpiry { get; set; }

        [StringLength(100)]
        [Column("password_reset_token")]
        public string? PasswordResetToken { get; set; }

        [Column("token_expiry")]
        public DateTime? TokenExpiry { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Member? MemberProfile { get; set; }
        
        public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<PaymentVerification> Verifications { get; set; } = new List<PaymentVerification>();
    }
}
