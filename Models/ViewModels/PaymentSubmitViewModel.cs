using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GoIGymMS.Models.ViewModels
{
    public class PaymentSubmitViewModel
    {
        [Required(ErrorMessage = "Please select a membership plan.")]
        [Display(Name = "Membership Plan")]
        public string MembershipType { get; set; } = string.Empty; // Monthly, Quarterly, HalfYearly, Annual

        [Required(ErrorMessage = "UTR / Transaction Number is required.")]
        [StringLength(100)]
        [Display(Name = "UTR / Transaction Number")]
        public string UtrNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Bank Name is required.")]
        [StringLength(100)]
        [Display(Name = "Bank Name")]
        public string BankName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Amount Paid is required.")]
        [Range(1, 100000, ErrorMessage = "Please enter a valid amount.")]
        [Display(Name = "Amount Paid (INR)")]
        public decimal AmountPaid { get; set; }

        [Required(ErrorMessage = "Payment Date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Payment Date")]
        public DateTime PaymentDate { get; set; }

        [Required(ErrorMessage = "Payment Receipt screenshot or PDF is required.")]
        [Display(Name = "Upload Receipt (PDF/PNG/JPG)")]
        public IFormFile ReceiptFile { get; set; } = null!;
    }
}
