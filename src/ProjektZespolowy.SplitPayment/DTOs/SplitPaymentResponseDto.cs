using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.DTOs;

public class SplitPaymentResponseDto
{
    public Guid RequestId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public SplitType SplitType { get; set; }
    public string? Description { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<UserPaymentDto> UserPayments { get; set; } = new();
    public string PaymentUrl { get; set; } = string.Empty;
    public List<BillItemInputDto> Items { get; set; } = new();
}

public class UserPaymentDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? Percentage { get; set; }
    public UserPaymentStatus Status { get; set; }
}
