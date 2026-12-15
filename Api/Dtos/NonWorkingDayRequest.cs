using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class NonWorkingDayRequest
{
    public DateOnly Date { get; set; }
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;
    public NonWorkingDayType Type { get; set; }
}
