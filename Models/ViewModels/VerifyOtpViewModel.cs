using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class VerifyOtpViewModel
    {
        [Required]
        public string EmployeeCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "OTP code is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be exactly 6 digits.")]
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "OTP must contain only numbers.")]
        public string OtpCode { get; set; } = string.Empty;
    }
}
