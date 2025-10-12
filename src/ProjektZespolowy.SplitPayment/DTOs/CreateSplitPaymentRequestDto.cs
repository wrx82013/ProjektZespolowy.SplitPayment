using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.DTOs;

public class CreateSplitPaymentRequestDto
{
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "PLN";
    public SplitType SplitType { get; set; }
    public string? Description { get; set; }
    public List<UserPaymentInputDto> Users { get; set; } = new();
}

public class UserPaymentInputDto
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;

    // For percentage split (0-100)
    public decimal? Percentage { get; set; }

    // For custom split (specific amount)
    public decimal? Amount { get; set; }
}
