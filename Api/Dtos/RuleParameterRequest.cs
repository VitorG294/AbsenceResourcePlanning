using System.ComponentModel.DataAnnotations;

namespace Api.Dtos;

public class RuleParameterRequest
{
    [Required]
    [StringLength(100)]
    public string Key { get; set; } = string.Empty;
    public decimal? DecimalValue { get; set; }
    [StringLength(500)]
    public string? TextValue { get; set; }
    public DateOnly EffectiveFrom { get; set; }
}
