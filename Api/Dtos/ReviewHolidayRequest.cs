using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public class ReviewHolidayRequest
{
    [Required]
    public Guid ReviewedByEmployeeId { get; set; }

    [StringLength(500)]
    public string? DecisionComment { get; set; }
}