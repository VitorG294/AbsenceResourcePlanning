namespace Infrastructure.Entities;

public enum NonWorkingDayType
{
    PublicHoliday,
    CompanyDay
}

public class NonWorkingDay
{
    public Guid NonWorkingDayId { get; set; } = Guid.NewGuid();

    public DateOnly Date { get; set; }

    public string Name { get; set; } = string.Empty;

    public NonWorkingDayType Type { get; set; }
}