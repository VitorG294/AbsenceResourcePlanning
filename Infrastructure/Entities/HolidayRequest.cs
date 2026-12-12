namespace Infrastructure.Entities;

public enum HolidayRequestStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled
}

public class HolidayRequest
{
    public Guid HolidayRequestId { get; set; } = Guid.NewGuid();

    public Guid EmployeeId { get; set; }

    public HolidayAccountType AccountType { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;

    public HolidayRequestStatus Status { get; set; } =
        HolidayRequestStatus.Pending;

    public Guid? ReviewedByEmployeeId { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public string? DecisionComment { get; set; }
}