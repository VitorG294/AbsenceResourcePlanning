namespace Infrastructure.Entities;

public enum HolidayTransactionType
{
    Accrual,
    HolidayTaken,
    Expiry,
    Transfer,
    Adjustment,
    Payout
}

public class HolidayAccountTransaction
{
    public Guid HolidayAccountTransactionId { get; set; } = Guid.NewGuid();

    public Guid HolidayAccountId { get; set; }

    public HolidayTransactionType TransactionType { get; set; }

    public decimal Amount { get; set; }

    public DateOnly TransactionDate { get; set; }

    public string Description { get; set; } = string.Empty;
}