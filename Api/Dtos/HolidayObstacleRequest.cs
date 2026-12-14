using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class HolidayObstacleRequest
{
    [Required]
    public Guid EmployeeId { get; set; }
    public Guid? HolidayRequestId { get; set; }
    public HolidayObstacleType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Required]
    [StringLength(1000)]
    public string Reason { get; set; } = string.Empty;
    public bool DocumentationRequired { get; set; }
    public bool DocumentationProvided { get; set; }
}
