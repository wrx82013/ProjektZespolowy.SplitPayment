namespace ProjektZespolowy.SplitPayment.Models;

public class UserPayment
{
    public Guid Id { get; set; }
    public Guid SplitPaymentRequestId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? Percentage { get; set; }
    public UserPaymentStatus Status { get; set; }
    public DateTime? PaidAt { get; set; }

    // Navigation property
    public SplitPaymentRequest SplitPaymentRequest { get; set; } = null!;
}

public enum UserPaymentStatus
{
    Pending = 0,
    Paid = 1,
    Failed = 2,
    Refunded = 3
}
