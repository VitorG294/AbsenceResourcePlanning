using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class HolidayPayoutRequest
{
    [Required]
    public Guid EmployeeId { get; set; }
    [Required]
    public Guid HolidayAccountId { get; set; }
    public HolidayAccountType AccountType { get; set; }
    public HolidayPayoutTrigger Trigger { get; set; }
    public DateOnly TriggerDate { get; set; }
    [StringLength(1000)]
    public string? Note { get; set; }
}
