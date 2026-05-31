using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GoIGymMS.Data;
using GoIGymMS.Models.Entities;
using GoIGymMS.Models.ViewModels;
using GoIGymMS.Services.Interfaces;
using System.Data;

namespace GoIGymMS.Controllers
{
    [Authorize(Roles = "Member")]
    public class MemberController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfGenerator _pdfGenerator;
        private readonly IAuditLogger _auditLogger;

        public MemberController(ApplicationDbContext context, IPdfGenerator pdfGenerator, IAuditLogger auditLogger)
        {
            _context = context;
            _pdfGenerator = pdfGenerator;
            _auditLogger = auditLogger;
        }

        public async Task<IActionResult> Index()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var member = await _context.Members
                .Include(m => m.User)
                .Include(m => m.Memberships)
                    .ThenInclude(ms => ms.Payment)
                .Include(m => m.SlotAllocations)
                    .ThenInclude(sa => sa.Slot)
                .Include(m => m.Attendances)
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(member);
        }

        [HttpGet]
        public async Task<IActionResult> SubmitPayment()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var member = await _context.Members
                .Include(m => m.Memberships)
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var activeOrPending = member.Memberships.Any(m => m.Status == "Active" || m.Status == "Pending Approval");
            if (activeOrPending)
            {
                TempData["ErrorMessage"] = "You already have an active or pending membership application.";
                return RedirectToAction("Index");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitPayment(PaymentSubmitViewModel model)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var member = await _context.Members
                .Include(m => m.Memberships)
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (member == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var utrExists = await _context.Payments.AnyAsync(p => p.UtrNumber == model.UtrNumber);
            if (utrExists)
            {
                ModelState.AddModelError("UtrNumber", "This UTR / Transaction Number has already been submitted.");
                return View(model);
            }

            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            var extension = Path.GetExtension(model.ReceiptFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("ReceiptFile", "Only PDF, JPG, JPEG, and PNG files are allowed.");
                return View(model);
            }

            if (model.ReceiptFile.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("ReceiptFile", "Receipt file size must not exceed 5MB.");
                return View(model);
            }

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receipts");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }
            var uniqueFileName = Guid.NewGuid().ToString("N") + extension;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await model.ReceiptFile.CopyToAsync(fileStream);
            }
            var receiptPath = $"/uploads/receipts/{uniqueFileName}";

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var membership = new Membership
                {
                    MemberId = member.Id,
                    MembershipType = model.MembershipType,
                    Status = "Pending Approval",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Memberships.Add(membership);
                await _context.SaveChangesAsync();

                var payment = new Payment
                {
                    MembershipId = membership.Id,
                    UtrNumber = model.UtrNumber,
                    BankName = model.BankName,
                    AmountPaid = model.AmountPaid,
                    PaymentDate = model.PaymentDate,
                    ReceiptPath = receiptPath,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                var ip = Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
                var auditLogger = HttpContext.RequestServices.GetRequiredService<IAuditLogger>();
                await auditLogger.LogAsync(userId, "PAYMENT_SUBMITTED", ip, $"UTR: {model.UtrNumber}, Plan: {model.MembershipType}");

                TempData["SuccessMessage"] = "Payment details submitted successfully! Gym staff will verify your payment manually.";
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "An error occurred while saving payment records. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> SelectSlot()
        {
            var member = await GetCurrentMemberAsync();
            if (member == null || !await HasActiveMembershipAsync(member.Id))
            {
                TempData["ErrorMessage"] = "An active membership is required before selecting a slot.";
                return RedirectToAction("Index");
            }

            ViewBag.CurrentAllocation = await _context.SlotAllocations.Include(a => a.Slot)
                .FirstOrDefaultAsync(a => a.MemberId == member.Id);
            var slots = await _context.Slots.Include(s => s.SlotAllocations).Where(s => s.IsActive).OrderBy(s => s.StartTime).ToListAsync();
            return View(slots);
        }

        [HttpPost]
        public async Task<IActionResult> SelectSlot(int slotId)
        {
            var member = await GetCurrentMemberAsync();
            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var target = await _context.Slots.Include(s => s.SlotAllocations).FirstOrDefaultAsync(s => s.Id == slotId && s.IsActive);
            if (member == null || target == null || !await HasActiveMembershipAsync(member.Id))
            {
                TempData["ErrorMessage"] = "The requested slot is unavailable.";
                return RedirectToAction("Index");
            }

            var current = await _context.SlotAllocations.FirstOrDefaultAsync(a => a.MemberId == member.Id);
            if (current?.SlotId == target.Id)
            {
                TempData["Message"] = "You are already registered for that slot.";
                return RedirectToAction("SelectSlot");
            }

            var allocated = target.SlotAllocations.Count(a => a.Status == "Allocated");
            var waitlisted = target.SlotAllocations.Count(a => a.Status == "Waitlisted");
            var newStatus = allocated < target.Capacity ? "Allocated" : "Waitlisted";
            if (newStatus == "Waitlisted" && waitlisted >= target.WaitlistCapacity)
            {
                TempData["ErrorMessage"] = "This slot and its waitlist are full.";
                return RedirectToAction("SelectSlot");
            }

            if (current != null)
            {
                var oldSlotId = current.SlotId;
                var openedAllocatedPlace = current.Status == "Allocated";
                _context.SlotAllocations.Remove(current);
                await _context.SaveChangesAsync();
                if (openedAllocatedPlace)
                {
                    await PromoteWaitlistAsync(oldSlotId);
                }
            }

            _context.SlotAllocations.Add(new SlotAllocation { MemberId = member.Id, SlotId = target.Id, Status = newStatus });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await AuditAsync(member.UserId, "SLOT_SELECTION", $"SlotId: {target.Id}, Status: {newStatus}");
            TempData["SuccessMessage"] = newStatus == "Allocated" ? "Your gym slot has been allocated." : "The slot is full. You have been added to the waitlist.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> ViewPass()
        {
            var member = await GetCurrentMemberAsync();
            if (member == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var pass = await _context.QrPasses.Include(q => q.Member).Include(q => q.Membership)
                .Where(q => q.MemberId == member.Id && q.IsActive)
                .OrderByDescending(q => q.CreatedAt).FirstOrDefaultAsync();
            return View(pass);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPass()
        {
            var member = await GetCurrentMemberAsync();
            if (member == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var pass = await _context.QrPasses.Include(q => q.Membership)
                .Where(q => q.MemberId == member.Id && q.IsActive)
                .OrderByDescending(q => q.CreatedAt).FirstOrDefaultAsync();
            if (pass == null)
            {
                return NotFound();
            }

            return File(_pdfGenerator.GenerateGymPassPdf(member, pass.Membership, pass), "application/pdf", $"GymPass-{member.GymNumber}.pdf");
        }

        private async Task<Member?> GetCurrentMemberAsync()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return await _context.Members.FirstOrDefaultAsync(m => m.UserId == userId);
        }

        private Task<bool> HasActiveMembershipAsync(int memberId) =>
            _context.Memberships.AnyAsync(m => m.MemberId == memberId && m.Status == "Active" && m.EndDate >= DateTime.UtcNow.Date);

        private async Task PromoteWaitlistAsync(int slotId)
        {
            var next = await _context.SlotAllocations.Where(a => a.SlotId == slotId && a.Status == "Waitlisted")
                .OrderBy(a => a.CreatedAt).FirstOrDefaultAsync();
            if (next != null)
            {
                next.Status = "Allocated";
                await _context.SaveChangesAsync();
            }
        }

        private Task AuditAsync(int userId, string action, string details) =>
            _auditLogger.LogAsync(userId, action, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0", details);
    }
}
