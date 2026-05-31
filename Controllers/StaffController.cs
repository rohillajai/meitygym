using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GoIGymMS.Data;
using GoIGymMS.Models.Entities;
using GoIGymMS.Services.Interfaces;
using GoIGymMS.Models.ViewModels;

namespace GoIGymMS.Controllers
{
    [Authorize(Roles = "Staff,Admin")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditLogger _auditLogger;
        private readonly IEmailSender _emailSender;
        private readonly IQrCodeGenerator _qrCodeGenerator;

        public StaffController(ApplicationDbContext context, IAuditLogger auditLogger, IEmailSender emailSender, IQrCodeGenerator qrCodeGenerator)
        {
            _context = context;
            _auditLogger = auditLogger;
            _emailSender = emailSender;
            _qrCodeGenerator = qrCodeGenerator;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.PendingPaymentsCount = await _context.Payments.CountAsync(p => p.Status == "Pending");
            ViewBag.TotalMembersCount = await _context.Members.CountAsync();
            ViewBag.ActiveMembersCount = await _context.Memberships.CountAsync(m => m.Status == "Active");
            ViewBag.SlotLabels = await _context.Slots.OrderBy(s => s.StartTime).Select(s => s.Name).ToListAsync();
            ViewBag.SlotCounts = await _context.Slots.OrderBy(s => s.StartTime)
                .Select(s => s.SlotAllocations.Count(a => a.Status == "Allocated")).ToListAsync();
            
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> PendingPayments()
        {
            var pendingPayments = await _context.Memberships
                .Include(m => m.Member)
                .Include(m => m.Payment)
                .Where(m => m.Status == "Pending Approval" && m.Payment != null && m.Payment.Status == "Pending")
                .ToListAsync();

            return View(pendingPayments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePayment(int membershipId, string? remarks)
        {
            var staffUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(staffUserIdStr) || !int.TryParse(staffUserIdStr, out int staffUserId))
            {
                return RedirectToAction("Login", "Account");
            }

            var membership = await _context.Memberships
                .Include(m => m.Member)
                    .ThenInclude(m => m.User)
                .Include(m => m.Payment)
                .FirstOrDefaultAsync(m => m.Id == membershipId);

            if (membership == null || membership.Payment == null || membership.Payment.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Invalid membership application or already processed.";
                return RedirectToAction("PendingPayments");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Update Payment Status
                membership.Payment.Status = "Approved";
                
                // 2. Create Verification Audit Entry
                var verification = new PaymentVerification
                {
                    PaymentId = membership.Payment.Id,
                    VerifiedByUserId = staffUserId,
                    VerificationDate = DateTime.UtcNow,
                    Remarks = remarks
                };
                _context.PaymentVerifications.Add(verification);

                // 3. Compute active membership boundaries
                var startDate = DateTime.UtcNow.Date;
                var endDate = membership.MembershipType switch
                {
                    "Monthly" => startDate.AddMonths(1),
                    "Quarterly" => startDate.AddMonths(3),
                    "HalfYearly" => startDate.AddMonths(6),
                    "Annual" => startDate.AddYears(1),
                    _ => startDate.AddMonths(1)
                };

                membership.Status = "Active";
                membership.StartDate = startDate;
                membership.EndDate = endDate;

                // 4. Generate QR pass image
                var qrContent = $"GYM:{membership.Member.GymNumber}|NAME:{membership.Member.EmployeeName}|PLAN:{membership.MembershipType}|EXPIRY:{endDate:yyyy-MM-dd}";
                var qrImagePath = await _qrCodeGenerator.GenerateAndSaveQrCodeAsync(qrContent, $"pass_{membership.Member.GymNumber}_{membership.Id}.png");
                var qrPass = new QrPass
                {
                    MemberId = membership.MemberId,
                    MembershipId = membership.Id,
                    QrContent = qrContent,
                    QrImagePath = qrImagePath,
                    ValidityDate = endDate,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.QrPasses.Add(qrPass);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
                await _auditLogger.LogAsync(staffUserId, "PAYMENT_APPROVED", ip, $"MembershipId: {membershipId}, UTR: {membership.Payment.UtrNumber}");

                await _emailSender.SendEmailAsync(membership.Member.User.Email, "GMS Membership Approved", 
                    $"<h3>Congratulations!</h3><p>Your membership plan <b>{membership.MembershipType}</b> has been approved. Your Gym Digital Pass is now active and ready for download.</p>");

                TempData["SuccessMessage"] = $"Membership application for {membership.Member.EmployeeName} has been approved.";
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An error occurred while approving payment. Transaction rolled back.";
            }

            return RedirectToAction("PendingPayments");
        }

        [HttpGet]
        public async Task<IActionResult> ManageSlots()
        {
            return View(await BuildSlotDashboardAsync());
        }

        [HttpPost]
        public async Task<IActionResult> SaveSlot(SlotEditViewModel model)
        {
            if (!ModelState.IsValid || model.EndTime <= model.StartTime)
            {
                TempData["ErrorMessage"] = "Enter valid slot details. End time must be after start time.";
                return RedirectToAction("ManageSlots");
            }

            Slot slot;
            if (model.Id == 0)
            {
                slot = new Slot();
                _context.Slots.Add(slot);
            }
            else
            {
                slot = await _context.Slots.FindAsync(model.Id) ?? new Slot();
                if (slot.Id == 0)
                {
                    return NotFound();
                }
            }

            slot.Name = model.Name.Trim();
            slot.StartTime = model.StartTime;
            slot.EndTime = model.EndTime;
            slot.Capacity = model.Capacity;
            slot.WaitlistCapacity = model.WaitlistCapacity;
            slot.IsActive = model.IsActive;
            await _context.SaveChangesAsync();

            await AuditAsync("SLOT_SAVED", $"SlotId: {slot.Id}, Name: {slot.Name}");
            TempData["SuccessMessage"] = "Slot configuration saved.";
            return RedirectToAction("ManageSlots");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleSlot(int id)
        {
            var slot = await _context.Slots.FindAsync(id);
            if (slot == null)
            {
                return NotFound();
            }

            slot.IsActive = !slot.IsActive;
            await _context.SaveChangesAsync();
            await AuditAsync("SLOT_STATUS_CHANGED", $"SlotId: {slot.Id}, Active: {slot.IsActive}");
            return RedirectToAction("ManageSlots");
        }

        private async Task<SlotManagementViewModel> BuildSlotDashboardAsync()
        {
            var slots = await _context.Slots.Include(s => s.SlotAllocations).OrderBy(s => s.StartTime).ToListAsync();
            return new SlotManagementViewModel
            {
                Slots = slots.Select(s => new SlotOccupancyViewModel
                {
                    Slot = s,
                    AllocatedCount = s.SlotAllocations.Count(a => a.Status == "Allocated"),
                    WaitlistedCount = s.SlotAllocations.Count(a => a.Status == "Waitlisted")
                }).ToList()
            };
        }

        private async Task AuditAsync(string action, string details)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _auditLogger.LogAsync(userId, action, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0", details);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectPayment(int membershipId, string remarks)
        {
            if (string.IsNullOrWhiteSpace(remarks))
            {
                TempData["ErrorMessage"] = "Rejection remarks are mandatory.";
                return RedirectToAction("PendingPayments");
            }

            var staffUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(staffUserIdStr) || !int.TryParse(staffUserIdStr, out int staffUserId))
            {
                return RedirectToAction("Login", "Account");
            }

            var membership = await _context.Memberships
                .Include(m => m.Member)
                    .ThenInclude(m => m.User)
                .Include(m => m.Payment)
                .FirstOrDefaultAsync(m => m.Id == membershipId);

            if (membership == null || membership.Payment == null || membership.Payment.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Invalid membership application or already processed.";
                return RedirectToAction("PendingPayments");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Update Payment Status to Rejected
                membership.Payment.Status = "Rejected";

                // 2. Save audit remarks
                var verification = new PaymentVerification
                {
                    PaymentId = membership.Payment.Id,
                    VerifiedByUserId = staffUserId,
                    VerificationDate = DateTime.UtcNow,
                    Remarks = remarks
                };
                _context.PaymentVerifications.Add(verification);

                // 3. Mark Membership as Suspended
                membership.Status = "Suspended";

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
                await _auditLogger.LogAsync(staffUserId, "PAYMENT_REJECTED", ip, $"MembershipId: {membershipId}, UTR: {membership.Payment.UtrNumber}, Reason: {remarks}");

                await _emailSender.SendEmailAsync(membership.Member.User.Email, "GMS Membership Application Rejected", 
                    $"<h3>Membership Status Update</h3><p>Your offline payment transfer details were rejected due to: <i>{remarks}</i>. Please check details and submit again.</p>");

                TempData["SuccessMessage"] = $"Membership application for {membership.Member.EmployeeName} has been rejected.";
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An error occurred while rejecting payment. Transaction rolled back.";
            }

            return RedirectToAction("PendingPayments");
        }
    }
}
