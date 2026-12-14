namespace Infrastructure.Entities;

public enum HolidayAccountType
{
    Weeks1To5,
    Week6
}

public class HolidayAccount
{
    public Guid HolidayAccountId { get; set; } = Guid.NewGuid();

    public Guid EmployeeId { get; set; }

    public HolidayAccountType AccountType { get; set; }

    public decimal Balance { get; set; }

    public DateOnly EarningPeriodStart { get; set; }

    public DateOnly EarningPeriodEnd { get; set; }

    public DateOnly UsagePeriodStart { get; set; }

    public DateOnly UsagePeriodEnd { get; set; }

    public decimal EarnedInCurrentPeriod { get; set; }

    public decimal TakenInCurrentPeriod { get; set; }

    public decimal TransferredIn { get; set; }

    public decimal TransferredInUsed { get; set; }

    public decimal LiabilityDkk { get; set; }
}