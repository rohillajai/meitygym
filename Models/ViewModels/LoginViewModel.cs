using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Employee Code is required.")]
        [Display(Name = "Employee Code")]
        public string EmployeeCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }
}
