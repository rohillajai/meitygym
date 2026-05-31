using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using GoIGymMS.Data;
using GoIGymMS.Models.Entities;
using GoIGymMS.Models.ViewModels;
using GoIGymMS.Common;
using GoIGymMS.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoIGymMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly IAuditLogger _auditLogger;
        private readonly IConfiguration _configuration;

        public AccountController(ApplicationDbContext context, IEmailSender emailSender, IAuditLogger auditLogger, IConfiguration configuration)
        {
            _context = context;
            _emailSender = emailSender;
            _auditLogger = auditLogger;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.EmployeeCode == model.EmployeeCode);

            if (user == null || !PasswordHasher.VerifyPassword(model.Password, user.PasswordHash, user.Salt))
            {
                ModelState.AddModelError(string.Empty, "Invalid Employee Code or Password.");
                await _auditLogger.LogAsync(null, "FAILED_LOGIN", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0", $"EmployeeCode: {model.EmployeeCode}");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact support.");
                return View(model);
            }

            if (!user.IsEmailVerified)
            {
                user.OtpCode = GenerateOtp();
                user.OtpExpiry = DateTime.UtcNow.AddMinutes(15);
                await _context.SaveChangesAsync();

                await _emailSender.SendEmailAsync(user.Email, "GMS Account Verification - OTP", 
                    $"<h3>Welcome to GoI Gym Management System</h3><p>Your OTP for verification is <b>{user.OtpCode}</b>. It is valid for 15 minutes.</p>");

                TempData["Message"] = "Please verify your email address. An OTP has been sent to your email.";
                return RedirectToAction("VerifyOtp", new { employeeCode = user.EmployeeCode });
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.EmployeeCode),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.Name)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(20)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);
            await _auditLogger.LogAsync(user.Id, "USER_LOGIN", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0");

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToDashboard(user.Role.Name);
        }

        [HttpGet]
        public IActionResult VerifyOtp(string employeeCode)
        {
            var model = new VerifyOtpViewModel { EmployeeCode = employeeCode };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.EmployeeCode == model.EmployeeCode);

            if (user == null || user.OtpCode != model.OtpCode || user.OtpExpiry < DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "Invalid or expired OTP.");
                return View(model);
            }

            user.IsEmailVerified = true;
            user.OtpCode = null;
            user.OtpExpiry = null;
            await _context.SaveChangesAsync();

            await _auditLogger.LogAsync(user.Id, "EMAIL_VERIFICATION_SUCCESS", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0");

            TempData["SuccessMessage"] = "Email verified successfully! You can now log in.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeCode == model.EmployeeCode && u.Email == model.Email);
            if (user != null)
            {
                user.PasswordResetToken = Guid.NewGuid().ToString("N");
                user.OtpCode = GenerateOtp();
                user.TokenExpiry = DateTime.UtcNow.AddMinutes(15);
                user.OtpExpiry = DateTime.UtcNow.AddMinutes(15);
                await _context.SaveChangesAsync();

                await _emailSender.SendEmailAsync(user.Email, "GMS Password Reset Request", 
                    $"<h3>GMS Password Reset</h3><p>Your OTP to reset password is <b>{user.OtpCode}</b>. It is valid for 15 minutes.</p>");
            }

            TempData["SuccessMessage"] = "If the details match, a verification OTP has been sent to your email.";
            return RedirectToAction("ResetPassword", new { employeeCode = model.EmployeeCode });
        }

        [HttpGet]
        public IActionResult ResetPassword(string employeeCode)
        {
            var model = new ResetPasswordViewModel { EmployeeCode = employeeCode };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeCode == model.EmployeeCode);
            if (user == null || user.OtpCode != model.Token || user.OtpExpiry < DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "Invalid OTP or request expired.");
                return View(model);
            }

            var (hash, salt) = PasswordHasher.HashPassword(model.Password);
            user.PasswordHash = hash;
            user.Salt = salt;
            user.OtpCode = null;
            user.OtpExpiry = null;
            user.PasswordResetToken = null;
            user.TokenExpiry = null;
            await _context.SaveChangesAsync();

            await _auditLogger.LogAsync(user.Id, "PASSWORD_RESET_SUCCESS", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0");

            TempData["SuccessMessage"] = "Password reset successfully! You can now log in.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                await _auditLogger.LogAsync(userId, "USER_LOGOUT", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0");
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingUser = await _context.Users.AnyAsync(u => u.EmployeeCode == model.EmployeeCode || u.Email == model.Email);
            if (existingUser)
            {
                ModelState.AddModelError(string.Empty, "Employee Code or Email is already registered.");
                return View(model);
            }

            string error;
            if (!ValidateFile(model.Photograph, out error))
            {
                ModelState.AddModelError("Photograph", error);
            }
            if (!ValidateFile(model.GovernmentId, out error))
            {
                ModelState.AddModelError("GovernmentId", error);
            }
            if (!ValidateFile(model.MedicalCertificate, out error))
            {
                ModelState.AddModelError("MedicalCertificate", error);
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string photoPath = await SaveFileAsync(model.Photograph, "photographs");
            string idPath = await SaveFileAsync(model.GovernmentId, "documents");
            string medicalPath = await SaveFileAsync(model.MedicalCertificate, "documents");

            int currentYear = DateTime.UtcNow.Year;
            string prefix = $"GYM-{currentYear}-";
            var lastMember = await _context.Members
                .Where(m => m.GymNumber.StartsWith(prefix))
                .OrderByDescending(m => m.GymNumber)
                .FirstOrDefaultAsync();

            int seq = 1;
            if (lastMember != null)
            {
                var seqStr = lastMember.GymNumber.Replace(prefix, "");
                if (int.TryParse(seqStr, out int lastSeq))
                {
                    seq = lastSeq + 1;
                }
            }
            string gymNumber = $"{prefix}{seq.ToString("D5")}";

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var memberRole = await _context.Roles.FirstAsync(r => r.Name == "Member");
                var (hash, salt) = PasswordHasher.HashPassword(model.Password);

                var user = new User
                {
                    EmployeeCode = model.EmployeeCode,
                    Email = model.Email,
                    PasswordHash = hash,
                    Salt = salt,
                    MobileNumber = model.MobileNumber,
                    RoleId = memberRole.Id,
                    IsActive = true,
                    IsEmailVerified = false,
                    OtpCode = GenerateOtp(),
                    OtpExpiry = DateTime.UtcNow.AddMinutes(15),
                    CreatedAt = DateTime.UtcNow
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                var member = new Member
                {
                    UserId = user.Id,
                    GymNumber = gymNumber,
                    EmployeeName = model.EmployeeName,
                    Designation = model.Designation,
                    MinistryDepartment = model.MinistryDepartment,
                    Division = model.Division,
                    Address = model.Address,
                    Gender = model.Gender,
                    DateOfBirth = model.DateOfBirth,
                    EmergencyContactName = model.EmergencyContactName,
                    EmergencyContactPhone = model.EmergencyContactPhone,
                    PhotographPath = photoPath,
                    GovernmentIdPath = idPath,
                    MedicalCertificatePath = medicalPath,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Members.Add(member);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                await _emailSender.SendEmailAsync(user.Email, "GMS Account Verification - OTP", 
                    $"<h3>Welcome to GoI Gym Management System</h3><p>Your OTP for verification is <b>{user.OtpCode}</b>. It is valid for 15 minutes.</p>");

                await _auditLogger.LogAsync(null, "USER_REGISTRATION_SUCCESS", Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0", $"EmployeeCode: {model.EmployeeCode}, GymNumber: {gymNumber}");

                TempData["Message"] = "Registration successful! Please enter the OTP sent to your email to verify your account.";
                return RedirectToAction("VerifyOtp", new { employeeCode = user.EmployeeCode });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "An error occurred while saving your details. Please try again.");
                return View(model);
            }
        }

        private bool ValidateFile(IFormFile file, out string errorMessage)
        {
            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                errorMessage = "Only PDF, JPG, JPEG, and PNG files are allowed.";
                return false;
            }

            if (file.Length > 5 * 1024 * 1024)
            {
                errorMessage = "File size must not exceed 5MB.";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        private async Task<string> SaveFileAsync(IFormFile file, string subFolder)
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", subFolder);
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return $"/uploads/{subFolder}/{uniqueFileName}";
        }

        private IActionResult RedirectToDashboard(string? role = null)
        {
            if (role == "Admin" || User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }
            if (role == "Staff" || User.IsInRole("Staff"))
            {
                return RedirectToAction("Index", "Staff");
            }
            return RedirectToAction("Index", "Member");
        }

        private string GenerateOtp()
        {
            var fixedOtp = _configuration["Otp:FixedCode"];
            return string.IsNullOrWhiteSpace(fixedOtp)
                ? Random.Shared.Next(100000, 1000000).ToString()
                : fixedOtp;
        }
    }
}
