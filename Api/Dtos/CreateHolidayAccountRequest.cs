using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class CreateHolidayAccountRequest
{
    [Required]
    public Guid EmployeeId { get; set; }

    [Required]
    public HolidayAccountType AccountType { get; set; }

    [Range(0, 1000)]
    public decimal Balance { get; set; }

    [Required]
    public DateOnly EarningPeriodStart { get; set; }

    [Required]
    public DateOnly EarningPeriodEnd { get; set; }

    [Required]
    public DateOnly UsagePeriodStart { get; set; }

    [Required]
    public DateOnly UsagePeriodEnd { get; set; }
}