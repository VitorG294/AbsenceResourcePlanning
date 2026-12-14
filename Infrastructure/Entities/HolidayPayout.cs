namespace Infrastructure.Entities;

public enum HolidayPayoutTrigger
{
    Resignation,
    Dismissal,
    FifthWeekDeadline,
    Week6Deadline,
    HolidayObstacle,
    Retirement,
    LeavingLabourMarket,
    Death,
    ManualAccountingAdjustment,
    UnusedFirstFourWeeks
}

public enum HolidayPayoutStatus
{
    Pending,
    Approved,
    Paid,
    Cancelled
}

public enum HolidayPayoutDestination
{
    Direct,
    FeriepengeInfo,
    Estate,
    NotApplicable,
    HolidayFund
}

public class HolidayPayout
{
    public Guid HolidayPayoutId { get; set; } = Guid.NewGuid();
    public Guid? HolidayAccountId { get; set; }
    public Guid EmployeeId { get; set; }
    public HolidayAccountType AccountType { get; set; }
    public HolidayPayoutTrigger Trigger { get; set; }
    public decimal BalanceAtTrigger { get; set; }
    public decimal AmountDkk { get; set; }
    public decimal PercentageUsed { get; set; }
    public DateOnly TriggerDate { get; set; }
    public HolidayPayoutStatus Status { get; set; } = HolidayPayoutStatus.Pending;
    public DateOnly? PaidDate { get; set; }
    public string? Note { get; set; }
    public HolidayPayoutDestination Destination { get; set; } =
        HolidayPayoutDestination.Direct;
    public bool ReportedToFeriepengeInfo { get; set; }
}
