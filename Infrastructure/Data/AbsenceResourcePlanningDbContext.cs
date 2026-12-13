
using Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AbsenceResourcePlanningDbContext : DbContext
{
    public AbsenceResourcePlanningDbContext(
        DbContextOptions<AbsenceResourcePlanningDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<EmployeeWorkSchedule> EmployeeWorkSchedules =>
        Set<EmployeeWorkSchedule>();

    public DbSet<HolidayAccount> HolidayAccounts =>
        Set<HolidayAccount>();

    public DbSet<HolidayAccountTransaction> HolidayAccountTransactions =>
        Set<HolidayAccountTransaction>();

    public DbSet<HolidayRequest> HolidayRequests =>
        Set<HolidayRequest>();

    public DbSet<HolidayRequestDay> HolidayRequestDays =>
        Set<HolidayRequestDay>();

    public DbSet<NonWorkingDay> NonWorkingDays =>
        Set<NonWorkingDay>();

    public DbSet<UserAccount> UserAccounts =>
        Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure decimal precision.
        modelBuilder.Entity<EmployeeWorkSchedule>()
            .Property(s => s.WorkingHours)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.Balance)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccountTransaction>()
            .Property(t => t.Amount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayRequestDay>()
            .Property(d => d.DaysDeducted)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayRequestDay>()
            .Property(d => d.HoursDeducted)
            .HasPrecision(10, 2);

        // Configure primary keys.
        modelBuilder.Entity<Employee>()
            .HasKey(e => e.EmployeeId);

        modelBuilder.Entity<EmployeeWorkSchedule>()
            .HasKey(s => s.EmployeeWorkScheduleId);

        modelBuilder.Entity<HolidayAccount>()
            .HasKey(a => a.HolidayAccountId);

        modelBuilder.Entity<HolidayAccountTransaction>()
            .HasKey(t => t.HolidayAccountTransactionId);

        modelBuilder.Entity<HolidayRequest>()
            .HasKey(r => r.HolidayRequestId);

        modelBuilder.Entity<HolidayRequestDay>()
            .HasKey(d => d.HolidayRequestDayId);

        modelBuilder.Entity<NonWorkingDay>()
            .HasKey(d => d.NonWorkingDayId);

        modelBuilder.Entity<UserAccount>()
            .HasKey(u => u.UserAccountId);

        // Configure unique employee email addresses.
        modelBuilder.Entity<Employee>()
            .HasIndex(e => e.Email)
            .IsUnique();

        // Configure unique usernames.
        modelBuilder.Entity<UserAccount>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // Configure relationships.
        modelBuilder.Entity<EmployeeWorkSchedule>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(s => s.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HolidayAccount>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HolidayAccountTransaction>()
            .HasOne<HolidayAccount>()
            .WithMany()
            .HasForeignKey(t => t.HolidayAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HolidayRequest>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(r => r.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HolidayRequest>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(r => r.ReviewedByEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HolidayRequestDay>()
            .HasOne<HolidayRequest>()
            .WithMany()
            .HasForeignKey(d => d.HolidayRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserAccount>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
