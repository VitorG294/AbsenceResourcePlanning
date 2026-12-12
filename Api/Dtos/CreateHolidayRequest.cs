using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class CreateHolidayRequest
{
    [Required]
    public Guid EmployeeId { get; set; }

    [Required]
    public HolidayAccountType AccountType { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }
}