namespace Infrastructure.Entities;

public class HolidayRuleParameter
{
    public Guid HolidayRuleParameterId { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty;
    public decimal? DecimalValue { get; set; }
    public string? TextValue { get; set; }
    public DateOnly EffectiveFrom { get; set; }
}
