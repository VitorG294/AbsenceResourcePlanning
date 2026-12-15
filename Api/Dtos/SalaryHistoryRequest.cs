using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public class SalaryHistoryRequest
{
    [Required]
    public Guid EmployeeId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
    [Range(0, 100000000)]
    public decimal MonthlySalary { get; set; }
    [Range(0, 100000000)]
    public decimal HolidayQualifyingSalary { get; set; }
}
