using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class CreateEmployeeRequest
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(450)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;

    public DateOnly EmploymentStartDate { get; set; }

    public DateOnly? EmploymentEndDate { get; set; }

    public bool IsHourlyPaid { get; set; }

    public EmploymentEndReason? EmploymentEndReason { get; set; }
}