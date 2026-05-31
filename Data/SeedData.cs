using Microsoft.EntityFrameworkCore;
using GoIGymMS.Models.Entities;
using GoIGymMS.Common;

namespace GoIGymMS.Data
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

            // 1. Seed Roles
            if (!context.Roles.Any())
            {
                context.Roles.AddRange(
                    new Role { Name = "Admin", Description = "System Administrator with full privileges" },
                    new Role { Name = "Staff", Description = "Gym Staff for payment verification and attendance monitoring" },
                    new Role { Name = "Member", Description = "Government Employees registered for the gym" }
                );
                context.SaveChanges();
            }

            // 2. Seed Slots
            if (!context.Slots.Any())
            {
                context.Slots.AddRange(
                    new Slot
                    {
                        Name = "Morning",
                        StartTime = new TimeSpan(7, 0, 0),
                        EndTime = new TimeSpan(9, 0, 0),
                        Capacity = 50,
                        WaitlistCapacity = 10,
                        IsActive = true
                    },
                    new Slot
                    {
                        Name = "Lunch",
                        StartTime = new TimeSpan(13, 0, 0),
                        EndTime = new TimeSpan(14, 0, 0),
                        Capacity = 50,
                        WaitlistCapacity = 10,
                        IsActive = true
                    },
                    new Slot
                    {
                        Name = "Evening",
                        StartTime = new TimeSpan(17, 30, 0),
                        EndTime = new TimeSpan(20, 0, 0),
                        Capacity = 50,
                        WaitlistCapacity = 10,
                        IsActive = true
                    }
                );
                context.SaveChanges();
            }

            // 3. Seed Default Admin User
            if (!context.Users.Any(u => u.EmployeeCode == "ADMIN001"))
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var adminPassword = configuration["SeedAdmin:Password"];
                if (string.IsNullOrWhiteSpace(adminPassword))
                {
                    var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
                    logger.LogWarning("Default admin user was not created. Configure SeedAdmin:Password temporarily to seed the first administrator.");
                    return;
                }

                var adminRole = context.Roles.First(r => r.Name == "Admin");
                var (hash, salt) = PasswordHasher.HashPassword(adminPassword);

                context.Users.Add(new User
                {
                    EmployeeCode = "ADMIN001",
                    Email = "admin@gms.gov.in",
                    PasswordHash = hash,
                    Salt = salt,
                    MobileNumber = "9999999999",
                    RoleId = adminRole.Id,
                    IsActive = true,
                    IsEmailVerified = true,
                    CreatedAt = DateTime.UtcNow
                });
                context.SaveChanges();
            }

            // 4. Seed Development Staff User
            var seedConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            var staffPassword = seedConfiguration["SeedStaff:Password"];
            if (!string.IsNullOrWhiteSpace(staffPassword) && !context.Users.Any(u => u.EmployeeCode == "STAFF001"))
            {
                var staffRole = context.Roles.First(r => r.Name == "Staff");
                var (hash, salt) = PasswordHasher.HashPassword(staffPassword);
                context.Users.Add(new User
                {
                    EmployeeCode = "STAFF001",
                    Email = "staff@gms.gov.in",
                    PasswordHash = hash,
                    Salt = salt,
                    MobileNumber = "9999999998",
                    RoleId = staffRole.Id,
                    IsActive = true,
                    IsEmailVerified = true,
                    CreatedAt = DateTime.UtcNow
                });
                context.SaveChanges();
            }

            // 5. Seed Development Member User
            var memberPassword = seedConfiguration["SeedMember:Password"];
            if (!string.IsNullOrWhiteSpace(memberPassword) && !context.Users.Any(u => u.EmployeeCode == "MEMBER001"))
            {
                var memberRole = context.Roles.First(r => r.Name == "Member");
                var (hash, salt) = PasswordHasher.HashPassword(memberPassword);
                var yearPrefix = $"GYM-{DateTime.UtcNow.Year}-";
                var nextSequence = context.Members
                    .Where(m => m.GymNumber.StartsWith(yearPrefix))
                    .AsEnumerable()
                    .Select(m => int.TryParse(m.GymNumber[yearPrefix.Length..], out var sequence) ? sequence : 0)
                    .DefaultIfEmpty()
                    .Max() + 1;
                var memberUser = new User
                {
                    EmployeeCode = "MEMBER001",
                    Email = "member@gms.gov.in",
                    PasswordHash = hash,
                    Salt = salt,
                    MobileNumber = "9999999997",
                    RoleId = memberRole.Id,
                    IsActive = true,
                    IsEmailVerified = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.Users.Add(memberUser);
                context.SaveChanges();

                context.Members.Add(new Member
                {
                    UserId = memberUser.Id,
                    GymNumber = $"{yearPrefix}{nextSequence:D5}",
                    EmployeeName = "Demo Member",
                    Designation = "Section Officer",
                    MinistryDepartment = "MeitY",
                    Division = "Digital Services",
                    Address = "New Delhi",
                    Gender = "Other",
                    DateOfBirth = new DateTime(1990, 1, 1),
                    EmergencyContactName = "Emergency Contact",
                    EmergencyContactPhone = "9999999996",
                    PhotographPath = "/favicon.ico",
                    GovernmentIdPath = "/favicon.ico",
                    MedicalCertificatePath = "/favicon.ico",
                    CreatedAt = DateTime.UtcNow
                });
                context.SaveChanges();
            }
        }
    }
}
