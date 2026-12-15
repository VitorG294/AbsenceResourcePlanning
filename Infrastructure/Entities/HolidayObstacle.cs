namespace Infrastructure.Entities;

public enum HolidayObstacleType
{
    Illness,
    ParentalLeave,
    Strike,
    EmployerCancellation,
    ForceMajeure,
    Other
}

public class HolidayObstacle
{
    public Guid HolidayObstacleId { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Guid? HolidayRequestId { get; set; }
    public HolidayObstacleType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool DocumentationRequired { get; set; }
    public bool DocumentationProvided { get; set; }
    public decimal ReplacementDaysPreserved { get; set; }
    public decimal ReplacementHoursPreserved { get; set; }
}
