using Infrastructure.Entities;

namespace Api.Dtos;

public class EmployeeResponse
{
    public Guid EmployeeId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateOnly EmploymentStartDate { get; set; }

    public DateOnly? EmploymentEndDate { get; set; }

    public bool IsHourlyPaid { get; set; }

    public EmploymentEndReason? EmploymentEndReason { get; set; }
}