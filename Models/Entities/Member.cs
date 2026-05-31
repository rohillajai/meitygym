using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoIGymMS.Models.Entities
{
    [Table("members")]
    public class Member
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("user_id")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User User { get; set; } = null!;

        [Required]
        [StringLength(20)]
        [Column("gym_number")]
        public string GymNumber { get; set; } = string.Empty; // GYM-YYYY-00001

        [Required]
        [StringLength(100)]
        [Column("employee_name")]
        public string EmployeeName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("designation")]
        public string Designation { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("ministry_department")]
        public string MinistryDepartment { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Column("division")]
        public string Division { get; set; } = string.Empty;

        [Required]
        [Column("address")]
        public string Address { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        [Column("gender")]
        public string Gender { get; set; } = string.Empty;

        [Required]
        [Column("date_of_birth")]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [StringLength(100)]
        [Column("emergency_contact_name")]
        public string EmergencyContactName { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        [Column("emergency_contact_phone")]
        public string EmergencyContactPhone { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        [Column("photograph_path")]
        public string PhotographPath { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        [Column("government_id_path")]
        public string GovernmentIdPath { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        [Column("medical_certificate_path")]
        public string MedicalCertificatePath { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
        public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
        public ICollection<SlotAllocation> SlotAllocations { get; set; } = new List<SlotAllocation>();
        public ICollection<QrPass> QrPasses { get; set; } = new List<QrPass>();
    }
}
