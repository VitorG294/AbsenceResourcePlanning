namespace Infrastructure.Entities;

public class SalaryHistory
{
    public Guid SalaryHistoryId { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
    public decimal MonthlySalary { get; set; }
    public decimal HolidayQualifyingSalary { get; set; }
}
