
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

    public DbSet<SalaryHistory> SalaryHistories =>
        Set<SalaryHistory>();

    public DbSet<HolidayRuleParameter> HolidayRuleParameters =>
        Set<HolidayRuleParameter>();

    public DbSet<HolidayRulePreset> HolidayRulePresets =>
        Set<HolidayRulePreset>();

    public DbSet<HolidayTransferAgreement> HolidayTransferAgreements =>
        Set<HolidayTransferAgreement>();

    public DbSet<HolidayObstacle> HolidayObstacles =>
        Set<HolidayObstacle>();

    public DbSet<HolidayPayout> HolidayPayouts =>
        Set<HolidayPayout>();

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

        modelBuilder.Entity<HolidayAccount>()
            .HasIndex(a => new
            {
                a.EmployeeId,
                a.AccountType,
                a.EarningPeriodStart
            })
            .IsUnique();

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

        modelBuilder.Entity<SalaryHistory>()
            .HasKey(s => s.SalaryHistoryId);

        modelBuilder.Entity<HolidayRuleParameter>()
            .HasKey(p => p.HolidayRuleParameterId);

        modelBuilder.Entity<HolidayRulePreset>()
            .HasKey(p => p.HolidayRulePresetId);

        modelBuilder.Entity<HolidayTransferAgreement>()
            .HasKey(a => a.HolidayTransferAgreementId);

        modelBuilder.Entity<HolidayObstacle>()
            .HasKey(o => o.HolidayObstacleId);

        modelBuilder.Entity<HolidayPayout>()
            .HasKey(p => p.HolidayPayoutId);

        modelBuilder.Entity<SalaryHistory>()
            .Property(s => s.MonthlySalary)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalaryHistory>()
            .Property(s => s.HolidayQualifyingSalary)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.EarnedInCurrentPeriod)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.TakenInCurrentPeriod)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.TransferredIn)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.TransferredInUsed)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayAccount>()
            .Property(a => a.LiabilityDkk)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HolidayRuleParameter>()
            .Property(p => p.DecimalValue)
            .HasPrecision(18, 6);

        modelBuilder.Entity<HolidayTransferAgreement>()
            .Property(a => a.TransferredAmount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayTransferAgreement>()
            .Property(a => a.UsedAmount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayTransferAgreement>()
            .Property(a => a.SettledAmount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayObstacle>()
            .Property(o => o.ReplacementDaysPreserved)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayObstacle>()
            .Property(o => o.ReplacementHoursPreserved)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayPayout>()
            .Property(p => p.BalanceAtTrigger)
            .HasPrecision(10, 2);

        modelBuilder.Entity<HolidayPayout>()
            .Property(p => p.AmountDkk)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HolidayPayout>()
            .Property(p => p.PercentageUsed)
            .HasPrecision(10, 4);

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

        modelBuilder.Entity<HolidayRequestDay>()
            .HasOne<HolidayAccount>()
            .WithMany()
            .HasForeignKey(d => d.HolidayAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserAccount>()
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
