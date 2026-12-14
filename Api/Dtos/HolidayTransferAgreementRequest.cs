using System.ComponentModel.DataAnnotations;
using Infrastructure.Entities;

namespace Api.Dtos;

public class HolidayTransferAgreementRequest
{
    [Required]
    public Guid EmployeeId { get; set; }
    public HolidayAccountType AccountType { get; set; }
    public DateOnly AgreementDate { get; set; }
    public DateOnly FromPeriodEnd { get; set; }
    [Range(0, 100000)]
    public decimal TransferredAmount { get; set; }
    [StringLength(500)]
    public string? DocumentReference { get; set; }
}
