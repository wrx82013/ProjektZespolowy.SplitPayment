namespace ProjektZespolowy.SplitPayment.Models;

public class SplitPaymentRequest
{
    public Guid Id { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "PLN";
    public SplitType SplitType { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public PaymentStatus Status { get; set; }
    public string ItemsJson { get; set; } = "[]";

    // Navigation property
    public ICollection<UserPayment> UserPayments { get; set; } = new List<UserPayment>();
}

public enum SplitType
{
    Percentage = 0,
    Custom = 1
}

public enum PaymentStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}
