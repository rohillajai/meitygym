using System.Security.Claims;
using GoIGymMS.Data;
using GoIGymMS.Models.Entities;
using GoIGymMS.Models.ViewModels;
using GoIGymMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoIGymMS.Controllers
{
    [Authorize(Roles = "Staff,Admin")]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditLogger _auditLogger;

        public AttendanceController(ApplicationDbContext context, IAuditLogger auditLogger)
        {
            _context = context;
            _auditLogger = auditLogger;
        }

        [HttpGet]
        public async Task<IActionResult> Scanner()
        {
            return View(new GuardScanViewModel { RecentAttendances = await GetRecentAsync() });
        }

        [HttpPost]
        public async Task<IActionResult> Scanner(GuardScanViewModel model)
        {
            model.RecentAttendances = await GetRecentAsync();
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var now = DateTime.Now;
            var pass = await _context.QrPasses
                .Include(q => q.Member)
                .Include(q => q.Membership).ThenInclude(m => m.Payment)
                .FirstOrDefaultAsync(q => q.QrContent == model.QrContent.Trim());

            if (pass == null || !pass.IsActive)
            {
                return Result(model, false, "Pass not found or inactive.");
            }

            if (pass.ValidityDate.Date < now.Date || pass.Membership.Status != "Active" || pass.Membership.Payment?.Status != "Approved")
            {
                return Result(model, false, "Membership or approved payment is not valid.", pass);
            }

            var allocation = await _context.SlotAllocations
                .Include(a => a.Slot)
                .FirstOrDefaultAsync(a => a.MemberId == pass.MemberId && a.Status == "Allocated" && a.Slot.IsActive);

            if (allocation == null)
            {
                return Result(model, false, "No active allocated gym slot was found.", pass);
            }

            var openAttendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.MemberId == pass.MemberId && a.AttendanceDate == now.Date && a.ExitTime == null);

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (openAttendance != null)
            {
                openAttendance.ExitTime = now;
                await _context.SaveChangesAsync();
                await LogAsync(userId, "ATTENDANCE_EXIT", pass.Member.GymNumber);
                model.RecentAttendances = await GetRecentAsync();
                return Result(model, true, "Exit recorded successfully.", pass, allocation.Slot.Name, "EXIT");
            }

            if (now.TimeOfDay < allocation.Slot.StartTime || now.TimeOfDay > allocation.Slot.EndTime)
            {
                return Result(model, false, $"Entry denied outside the {allocation.Slot.Name} slot window.", pass, allocation.Slot.Name);
            }

            _context.Attendances.Add(new Attendance
            {
                MemberId = pass.MemberId,
                SlotId = allocation.SlotId,
                AttendanceDate = now.Date,
                EntryTime = now,
                ScannedByUserId = userId
            });
            await _context.SaveChangesAsync();
            await LogAsync(userId, "ATTENDANCE_ENTRY", pass.Member.GymNumber);
            model.RecentAttendances = await GetRecentAsync();
            return Result(model, true, "Entry recorded successfully.", pass, allocation.Slot.Name, "ENTRY");
        }

        private IActionResult Result(GuardScanViewModel model, bool allowed, string message, QrPass? pass = null, string? slot = null, string? action = null)
        {
            model.Result = new AttendanceScanResultViewModel
            {
                IsAllowed = allowed,
                Message = message,
                MemberName = pass?.Member.EmployeeName,
                GymNumber = pass?.Member.GymNumber,
                SlotName = slot,
                Action = action
            };
            return View(model);
        }

        private Task<List<Attendance>> GetRecentAsync() => _context.Attendances
            .Include(a => a.Member).Include(a => a.Slot)
            .OrderByDescending(a => a.EntryTime).Take(30).ToListAsync();

        private Task LogAsync(int userId, string action, string gymNumber) =>
            _auditLogger.LogAsync(userId, action, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0", $"GymNumber: {gymNumber}");
    }
}
