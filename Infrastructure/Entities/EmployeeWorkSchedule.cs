namespace Infrastructure.Entities;

public class EmployeeWorkSchedule
{
    public Guid EmployeeWorkScheduleId { get; set; } = Guid.NewGuid();

    public Guid EmployeeId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public decimal WorkingHours { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveUntil { get; set; }
}