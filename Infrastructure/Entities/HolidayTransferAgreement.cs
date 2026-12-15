namespace Infrastructure.Entities;

public class HolidayTransferAgreement
{
    public Guid HolidayTransferAgreementId { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public HolidayAccountType AccountType { get; set; }
    public DateOnly AgreementDate { get; set; }
    public DateOnly FromPeriodEnd { get; set; }
    public decimal TransferredAmount { get; set; }
    public decimal UsedAmount { get; set; }
    public decimal SettledAmount { get; set; }
    public string? DocumentReference { get; set; }
}
