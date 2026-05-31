using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("audit_logs")]
    public class AuditLog
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [StringLength(100)]
        [Column("action")]
        public string Action { get; set; } = string.Empty;

        [Required]
        [Column("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(45)]
        [Column("ip_address")]
        public string IpAddress { get; set; } = string.Empty;

        [Column("details")]
        public string? Details { get; set; }
    }
}
