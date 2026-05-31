using Microsoft.EntityFrameworkCore;
using GoIGymMS.Models.Entities;

namespace GoIGymMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Member> Members { get; set; } = null!;
        public DbSet<Slot> Slots { get; set; } = null!;
        public DbSet<Membership> Memberships { get; set; } = null!;
        public DbSet<Payment> Payments { get; set; } = null!;
        public DbSet<PaymentVerification> PaymentVerifications { get; set; } = null!;
        public DbSet<SlotAllocation> SlotAllocations { get; set; } = null!;
        public DbSet<Attendance> Attendances { get; set; } = null!;
        public DbSet<QrPass> QrPasses { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Unique Keys
            modelBuilder.Entity<Role>()
                .HasIndex(r => r.Name)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.EmployeeCode)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Member>()
                .HasIndex(m => m.GymNumber)
                .IsUnique();

            modelBuilder.Entity<Payment>()
                .HasIndex(p => p.UtrNumber)
                .IsUnique();

            modelBuilder.Entity<SlotAllocation>()
                .HasIndex(sa => sa.MemberId)
                .IsUnique();

            // Self-referential cascading behaviors
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Member>()
                .HasOne(m => m.User)
                .WithOne(u => u.MemberProfile)
                .HasForeignKey<Member>(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Membership>()
                .HasOne(m => m.Member)
                .WithMany(me => me.Memberships)
                .HasForeignKey(m => m.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Membership)
                .WithOne(m => m.Payment)
                .HasForeignKey<Payment>(p => p.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PaymentVerification>()
                .HasOne(pv => pv.Payment)
                .WithOne(p => p.Verification)
                .HasForeignKey<PaymentVerification>(pv => pv.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PaymentVerification>()
                .HasOne(pv => pv.VerifiedByUser)
                .WithMany(u => u.Verifications)
                .HasForeignKey(pv => pv.VerifiedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SlotAllocation>()
                .HasOne(sa => sa.Member)
                .WithMany(m => m.SlotAllocations)
                .HasForeignKey(sa => sa.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SlotAllocation>()
                .HasOne(sa => sa.Slot)
                .WithMany(s => s.SlotAllocations)
                .HasForeignKey(sa => sa.SlotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Member)
                .WithMany(m => m.Attendances)
                .HasForeignKey(a => a.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Slot)
                .WithMany(s => s.Attendances)
                .HasForeignKey(a => a.SlotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.ScannedByUser)
                .WithMany()
                .HasForeignKey(a => a.ScannedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<QrPass>()
                .HasOne(qp => qp.Member)
                .WithMany(m => m.QrPasses)
                .HasForeignKey(qp => qp.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<QrPass>()
                .HasOne(qp => qp.Membership)
                .WithOne(ms => ms.QrPass)
                .HasForeignKey<QrPass>(qp => qp.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AuditLog>()
                .HasOne(al => al.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(al => al.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
