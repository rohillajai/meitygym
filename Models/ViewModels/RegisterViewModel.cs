using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class RegisterViewModel
    {
        // Account Details
        [Required(ErrorMessage = "Employee Code is required.")]
        [StringLength(50)]
        [Display(Name = "Employee Code")]
        public string EmployeeCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Invalid Email Address.")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm Password is required.")]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile Number is required.")]
        [Phone]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Invalid Indian Mobile Number (10 digits starting with 6-9).")]
        [Display(Name = "Mobile Number")]
        public string MobileNumber { get; set; } = string.Empty;

        // Profile Details
        [Required(ErrorMessage = "Employee Name is required.")]
        [StringLength(100)]
        [Display(Name = "Employee Name")]
        public string EmployeeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Designation is required.")]
        [StringLength(100)]
        public string Designation { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ministry/Department is required.")]
        [StringLength(100)]
        [Display(Name = "Ministry / Department")]
        public string MinistryDepartment { get; set; } = string.Empty;

        [Required(ErrorMessage = "Division is required.")]
        [StringLength(100)]
        public string Division { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required.")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Gender is required.")]
        [StringLength(10)]
        public string Gender { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of Birth is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Emergency Contact Name is required.")]
        [StringLength(100)]
        [Display(Name = "Emergency Contact Name")]
        public string EmergencyContactName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Emergency Contact Phone is required.")]
        [Phone]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Invalid Emergency Mobile Number.")]
        [Display(Name = "Emergency Contact Phone")]
        public string EmergencyContactPhone { get; set; } = string.Empty;

        // Document Uploads
        [Required(ErrorMessage = "Photograph is required.")]
        [Display(Name = "Upload Photograph")]
        public IFormFile Photograph { get; set; } = null!;

        [Required(ErrorMessage = "Government ID is required.")]
        [Display(Name = "Upload Government ID (PDF/PNG/JPG)")]
        public IFormFile GovernmentId { get; set; } = null!;

        [Required(ErrorMessage = "Medical Fitness Certificate is required.")]
        [Display(Name = "Upload Medical Certificate (PDF/PNG/JPG)")]
        public IFormFile MedicalCertificate { get; set; } = null!;
    }
}
