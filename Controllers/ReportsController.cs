using System.Text;
using GoIGymMS.Data;
using GoIGymMS.Models.ViewModels;
using GoIGymMS.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoIGymMS.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfGenerator _pdfGenerator;

        public ReportsController(ApplicationDbContext context, IPdfGenerator pdfGenerator)
        {
            _context = context;
            _pdfGenerator = pdfGenerator;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string reportType = "collections", DateTime? fromDate = null, DateTime? toDate = null)
        {
            var model = new ReportsViewModel { ReportType = reportType, FromDate = fromDate, ToDate = toDate };
            switch (reportType)
            {
                case "defaulters":
                    model.Memberships = await _context.Memberships.Include(m => m.Member).Include(m => m.Payment)
                        .Where(m => m.Status != "Active").OrderByDescending(m => m.CreatedAt).Take(300).ToListAsync();
                    break;
                case "expiries":
                    model.Memberships = await _context.Memberships.Include(m => m.Member).Include(m => m.Payment)
                        .Where(m => m.EndDate != null).OrderBy(m => m.EndDate).Take(300).ToListAsync();
                    break;
                case "slots":
                    model.Slots = await _context.Slots.Include(s => s.SlotAllocations).OrderBy(s => s.StartTime)
                        .Select(s => new SlotOccupancyViewModel
                        {
                            Slot = s,
                            AllocatedCount = s.SlotAllocations.Count(a => a.Status == "Allocated"),
                            WaitlistedCount = s.SlotAllocations.Count(a => a.Status == "Waitlisted")
                        }).ToListAsync();
                    break;
                case "attendance":
                    model.Attendances = await AttendanceQuery(fromDate, toDate).Take(500).ToListAsync();
                    break;
                case "audit":
                    model.AuditLogs = await _context.AuditLogs.Include(a => a.User).OrderByDescending(a => a.Timestamp).Take(500).ToListAsync();
                    break;
                default:
                    model.ReportType = "collections";
                    model.Payments = await PaymentQuery(fromDate, toDate).Take(500).ToListAsync();
                    break;
            }
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(string reportType = "collections", DateTime? fromDate = null, DateTime? toDate = null)
        {
            var rows = new List<string[]>();
            if (reportType == "attendance")
            {
                rows.Add(new[] { "Gym Number", "Employee Name", "Slot", "Date", "Entry", "Exit" });
                rows.AddRange((await AttendanceQuery(fromDate, toDate).ToListAsync()).Select(a => new[]
                {
                    a.Member.GymNumber, a.Member.EmployeeName, a.Slot.Name, a.AttendanceDate.ToString("yyyy-MM-dd"),
                    a.EntryTime.ToString("HH:mm:ss"), a.ExitTime?.ToString("HH:mm:ss") ?? ""
                }));
            }
            else if (reportType == "slots")
            {
                rows.Add(new[] { "Slot", "Start", "End", "Capacity", "Allocated", "Waitlisted", "Active" });
                rows.AddRange((await _context.Slots.Include(s => s.SlotAllocations).OrderBy(s => s.StartTime).ToListAsync()).Select(s => new[]
                {
                    s.Name, s.StartTime.ToString(), s.EndTime.ToString(), s.Capacity.ToString(),
                    s.SlotAllocations.Count(a => a.Status == "Allocated").ToString(),
                    s.SlotAllocations.Count(a => a.Status == "Waitlisted").ToString(), s.IsActive.ToString()
                }));
            }
            else if (reportType == "audit")
            {
                rows.Add(new[] { "Timestamp", "User", "Action", "IP Address", "Details" });
                rows.AddRange((await _context.AuditLogs.Include(a => a.User).OrderByDescending(a => a.Timestamp).Take(500).ToListAsync()).Select(a => new[]
                {
                    a.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"), a.User?.EmployeeCode ?? "System", a.Action, a.IpAddress, a.Details ?? ""
                }));
            }
            else if (reportType == "defaulters" || reportType == "expiries")
            {
                var query = _context.Memberships.Include(m => m.Member).Include(m => m.Payment).AsQueryable();
                query = reportType == "defaulters" ? query.Where(m => m.Status != "Active") : query.Where(m => m.EndDate != null);
                rows.Add(new[] { "Gym Number", "Employee Name", "Plan", "Status", "Expiry", "Payment" });
                rows.AddRange((await query.OrderBy(m => m.EndDate).Take(500).ToListAsync()).Select(m => new[]
                {
                    m.Member.GymNumber, m.Member.EmployeeName, m.MembershipType, m.Status, m.EndDate?.ToString("yyyy-MM-dd") ?? "", m.Payment?.Status ?? ""
                }));
            }
            else
            {
                rows.Add(new[] { "UTR", "Gym Number", "Employee Name", "Plan", "Payment Date", "Amount", "Status" });
                rows.AddRange((await PaymentQuery(fromDate, toDate).ToListAsync()).Select(p => new[]
                {
                    p.UtrNumber, p.Membership.Member.GymNumber, p.Membership.Member.EmployeeName, p.Membership.MembershipType,
                    p.PaymentDate.ToString("yyyy-MM-dd"), p.AmountPaid.ToString("0.00"), p.Status
                }));
            }

            var content = string.Join(Environment.NewLine, rows.Select(r => string.Join("\t", r.Select(SanitizeCell))));
            return File(Encoding.UTF8.GetBytes(content), "application/vnd.ms-excel", $"{reportType}-{DateTime.UtcNow:yyyyMMdd}.xls");
        }

        [HttpGet]
        public async Task<IActionResult> ExportAttendancePdf(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var attendance = await AttendanceQuery(fromDate, toDate).ToListAsync();
            return File(_pdfGenerator.GenerateAttendanceReportPdf(attendance, "Attendance Report"), "application/pdf", $"attendance-{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        private IQueryable<Models.Entities.Payment> PaymentQuery(DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Payments.Include(p => p.Membership).ThenInclude(m => m.Member).OrderByDescending(p => p.PaymentDate).AsQueryable();
            if (fromDate.HasValue) query = query.Where(p => p.PaymentDate >= fromDate.Value.Date).OrderByDescending(p => p.PaymentDate);
            if (toDate.HasValue) query = query.Where(p => p.PaymentDate < toDate.Value.Date.AddDays(1)).OrderByDescending(p => p.PaymentDate);
            return query;
        }

        private IQueryable<Models.Entities.Attendance> AttendanceQuery(DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Attendances.Include(a => a.Member).Include(a => a.Slot).OrderByDescending(a => a.EntryTime).AsQueryable();
            if (fromDate.HasValue) query = query.Where(a => a.AttendanceDate >= fromDate.Value.Date).OrderByDescending(a => a.EntryTime);
            if (toDate.HasValue) query = query.Where(a => a.AttendanceDate < toDate.Value.Date.AddDays(1)).OrderByDescending(a => a.EntryTime);
            return query;
        }

        private static string SanitizeCell(string value) =>
            value.StartsWith('=') || value.StartsWith('+') || value.StartsWith('-') || value.StartsWith('@') ? $"'{value}" : value.Replace('\t', ' ').Replace('\n', ' ');
    }
}
