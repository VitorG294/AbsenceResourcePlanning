namespace Infrastructure.Entities;

public class Employee
{
    public Guid EmployeeId { get; set; } = Guid.NewGuid();

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateOnly EmploymentStartDate { get; set; }

    public DateOnly? EmploymentEndDate { get; set; }

    public bool IsHourlyPaid { get; set; }

    public EmploymentEndReason? EmploymentEndReason { get; set; }
}

public enum EmploymentEndReason
{
    Resignation,
    Dismissal,
    Retirement,
    LeavingLabourMarket,
    Death
}