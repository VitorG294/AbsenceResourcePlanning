using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public class EmployeeWorkScheduleRequest
{
    [Required]
    public Guid EmployeeId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    [Range(0, 24)]
    public decimal WorkingHours { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
}
