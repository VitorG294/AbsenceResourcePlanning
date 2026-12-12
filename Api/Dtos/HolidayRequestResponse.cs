using Infrastructure.Entities;

namespace Api.Dtos;

public class HolidayRequestResponse
{
    public Guid HolidayRequestId { get; set; }

    public Guid EmployeeId { get; set; }

    public HolidayAccountType AccountType { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public DateTimeOffset SubmittedAt { get; set; }

    public HolidayRequestStatus Status { get; set; }

    public Guid? ReviewedByEmployeeId { get; set; }

    public DateTimeOffset? ReviewedAt { get; set; }

    public string? DecisionComment { get; set; }
}