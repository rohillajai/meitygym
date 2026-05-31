using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GoIGymMS.Data;

namespace GoIGymMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalMembers = await _context.Members.CountAsync();
            ViewBag.ActiveMemberships = await _context.Memberships.CountAsync(m => m.Status == "Active");
            ViewBag.MonthlyCollections = await _context.Payments
                .Where(p => p.Status == "Approved" && p.PaymentDate >= DateTime.UtcNow.Date.AddDays(-30))
                .SumAsync(p => (decimal?)p.AmountPaid) ?? 0;
            ViewBag.TodayAttendance = await _context.Attendances.CountAsync(a => a.AttendanceDate == DateTime.Now.Date);
            ViewBag.SlotLabels = await _context.Slots.OrderBy(s => s.StartTime).Select(s => s.Name).ToListAsync();
            ViewBag.SlotCounts = await _context.Slots.OrderBy(s => s.StartTime)
                .Select(s => s.SlotAllocations.Count(a => a.Status == "Allocated")).ToListAsync();
            return View();
        }
    }
}
