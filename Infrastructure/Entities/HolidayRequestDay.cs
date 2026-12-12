namespace Infrastructure.Entities;

public class HolidayRequestDay
{
    public Guid HolidayRequestDayId { get; set; } = Guid.NewGuid();

    public Guid HolidayRequestId { get; set; }

    public DateOnly Date { get; set; }

    public decimal DaysDeducted { get; set; }

    public decimal HoursDeducted { get; set; }
}