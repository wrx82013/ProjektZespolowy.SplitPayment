using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.DTOs;

public class CreateSplitPaymentRequestDto
{
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "PLN";
    public SplitType SplitType { get; set; }
    public string? Description { get; set; }
    public List<BillItemInputDto> Items { get; set; } = new();
    public List<UserPaymentInputDto> Users { get; set; } = new();
}

public class UserPaymentInputDto
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;

    /// <summary>
    /// When true the user is completely excluded from the calculation (allows 0%).
    /// </summary>
    public bool IsExcluded { get; set; }

    // For percentage split (0-100)
    public decimal? Percentage { get; set; }

    // For custom split (specific amount)
    public decimal? Amount { get; set; }

    /// <summary>
    /// Items that should be skipped just for this user.
    /// </summary>
    public List<string> ExcludedItemIds { get; set; } = new();
}

public class BillItemInputDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "PLN";
}
