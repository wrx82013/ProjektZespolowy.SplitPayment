using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProjektZespolowy.SplitPayment.Data;
using ProjektZespolowy.SplitPayment.DTOs;
using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.Services;

public class SplitPaymentService : ISplitPaymentService
{
    private readonly SplitPaymentDbContext _context;
    private readonly IConfiguration _configuration;

    private static readonly Dictionary<string, decimal> CurrencyToPlnRate = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PLN"] = 1m,
        ["USD"] = 4m,
        ["EUR"] = 4.5m,
        ["GBP"] = 5m
    };

    public SplitPaymentService(SplitPaymentDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<SplitPaymentResponseDto> CreateSplitPaymentAsync(CreateSplitPaymentRequestDto request, string? frontendBaseUrl = null)
    {
        // Validate request
        var (isValid, errors) = ValidateRequest(request);
        if (!isValid)
        {
            throw new ValidationException(string.Join(", ", errors));
        }

        var normalizedCurrency = NormalizeCurrency(request.Currency);

        // Create split payment request entity
        var splitPaymentRequest = new SplitPaymentRequest
        {
            Id = Guid.NewGuid(),
            Currency = normalizedCurrency,
            SplitType = request.SplitType,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            Status = PaymentStatus.Pending,
            ItemsJson = JsonSerializer.Serialize(request.Items ?? new())
        };

        // Calculate amounts based on split type
        var userPayments = CalculateUserPayments(splitPaymentRequest.Id, request, normalizedCurrency, out var totalAmount);
        splitPaymentRequest.TotalAmount = totalAmount;

        splitPaymentRequest.UserPayments = userPayments;

        // Save to database
        _context.SplitPaymentRequests.Add(splitPaymentRequest);
        await _context.SaveChangesAsync();

        // Generate payment URL
        var paymentUrl = $"{ResolveFrontendUrl(frontendBaseUrl)}/payment/{splitPaymentRequest.Id}";

        // Map to response DTO
        return new SplitPaymentResponseDto
        {
            RequestId = splitPaymentRequest.Id,
            TotalAmount = splitPaymentRequest.TotalAmount,
            Currency = splitPaymentRequest.Currency,
            SplitType = splitPaymentRequest.SplitType,
            Description = splitPaymentRequest.Description,
            Status = splitPaymentRequest.Status,
            CreatedAt = splitPaymentRequest.CreatedAt,
            PaymentUrl = paymentUrl,
            Items = request.Items ?? new(),
            UserPayments = userPayments.Select(up => new UserPaymentDto
            {
                Id = up.Id,
                UserId = up.UserId,
                UserName = up.UserName,
                UserEmail = up.UserEmail,
                Amount = up.Amount,
                Percentage = up.Percentage,
                Status = up.Status
            }).ToList()
        };
    }

    public async Task<SplitPaymentResponseDto?> GetSplitPaymentAsync(Guid requestId, string? frontendBaseUrl = null)
    {
        var splitPayment = await _context.SplitPaymentRequests
            .Include(sp => sp.UserPayments)
            .FirstOrDefaultAsync(sp => sp.Id == requestId);

        if (splitPayment == null)
            return null;

        var paymentUrl = $"{ResolveFrontendUrl(frontendBaseUrl)}/payment/{splitPayment.Id}";
        var items = DeserializeItems(splitPayment.ItemsJson);

        return new SplitPaymentResponseDto
        {
            RequestId = splitPayment.Id,
            TotalAmount = splitPayment.TotalAmount,
            Currency = splitPayment.Currency,
            SplitType = splitPayment.SplitType,
            Description = splitPayment.Description,
            Status = splitPayment.Status,
            CreatedAt = splitPayment.CreatedAt,
            PaymentUrl = paymentUrl,
            Items = items,
            UserPayments = splitPayment.UserPayments.Select(up => new UserPaymentDto
            {
                Id = up.Id,
                UserId = up.UserId,
                UserName = up.UserName,
                UserEmail = up.UserEmail,
                Amount = up.Amount,
                Percentage = up.Percentage,
                Status = up.Status
            }).ToList()
        };
    }

    public (bool IsValid, List<string> Errors) ValidateRequest(CreateSplitPaymentRequestDto request)
    {
        var errors = new List<string>();
        var targetCurrency = NormalizeCurrency(request.Currency);

        if (request.Items == null || !request.Items.Any())
        {
            errors.Add("At least one item must be provided");
        }
        else
        {
            foreach (var item in request.Items)
            {
                var normalizedItemCurrency = string.IsNullOrWhiteSpace(item.Currency)
                    ? string.Empty
                    : item.Currency.Trim().ToUpperInvariant();

                item.Currency = normalizedItemCurrency;

                if (string.IsNullOrWhiteSpace(item.Id))
                {
                    errors.Add("Every item must have a non-empty id");
                }

                if (item.Amount <= 0)
                {
                    errors.Add($"Item '{item.Name}' must have an amount greater than 0");
                }

                if (string.IsNullOrWhiteSpace(item.Currency))
                {
                    errors.Add($"Item '{item.Name}' currency is required");
                }
                else if (!CurrencyToPlnRate.ContainsKey(item.Currency))
                {
                    errors.Add($"Unsupported currency: {item.Currency}");
                }
            }

            var itemsTotal = CalculateTotalFromItems(request.Items, targetCurrency, errors);
            if (itemsTotal <= 0)
            {
                errors.Add("Sum of item amounts must be greater than 0");
            }
            else
            {
                request.TotalAmount = itemsTotal;
            }
        }

        if (request.Users == null || !request.Users.Any())
        {
            errors.Add("At least one user must be specified");
            return (errors.Count == 0, errors);
        }

        var userIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < request.Users.Count; i++)
        {
            var user = request.Users[i];
            if (string.IsNullOrWhiteSpace(user.UserId))
                errors.Add($"User {i + 1}: UserId is required");
            else if (!userIds.Add(user.UserId))
                errors.Add($"User {user.UserId}: Duplicate UserId detected");

            if (string.IsNullOrWhiteSpace(user.UserName))
                errors.Add($"User {i + 1}: UserName is required");

            if (string.IsNullOrWhiteSpace(user.UserEmail))
                errors.Add($"User {i + 1}: UserEmail is required");

            if (!user.IsExcluded)
            {
                if (request.SplitType == SplitType.Percentage)
                {
                    if (!user.Percentage.HasValue || user.Percentage.Value < 0)
                        errors.Add($"User {user.UserName}: Percentage must be 0 or greater");
                }
                else if (request.SplitType == SplitType.Custom)
                {
                    if (!user.Amount.HasValue || user.Amount.Value < 0)
                        errors.Add($"User {user.UserName}: Amount must be 0 or greater");
                }
            }

            if (user.ExcludedItemIds.Any() && request.Items != null)
            {
                var unknownItemIds = user.ExcludedItemIds
                    .Where(id => request.Items.All(item => !string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                if (unknownItemIds.Any())
                {
                    errors.Add($"User {user.UserName}: Unknown item ids - {string.Join(", ", unknownItemIds)}");
                }
            }
        }

        if (request.SplitType == SplitType.Percentage && request.Items != null)
        {
            foreach (var item in request.Items)
            {
                var participants = request.Users
                    .Where(u => !u.IsExcluded && !(u.ExcludedItemIds?.Contains(item.Id) ?? false))
                    .ToList();

                if (!participants.Any())
                {
                    errors.Add($"Item '{item.Name}' has no participating users");
                    continue;
                }

                var totalWeight = participants.Sum(u => Math.Max(0, u.Percentage ?? 0));
                if (totalWeight <= 0)
                {
                    errors.Add($"Item '{item.Name}' must have at least one user with percentage above 0");
                }
            }

            var activeUsers = request.Users.Where(u => !u.IsExcluded).ToList();
            var totalPercentage = activeUsers.Sum(u => Math.Max(0, u.Percentage ?? 0));
            if (activeUsers.Any() && Math.Abs(totalPercentage - 100) > 0.01m)
            {
                errors.Add($"Total percentage must equal 100 (current: {totalPercentage})");
            }
        }

        if (request.SplitType == SplitType.Custom)
        {
            var activeUsers = request.Users.Where(u => !u.IsExcluded).ToList();
            var sumOfAmounts = activeUsers.Sum(u => u.Amount ?? 0);
            var totalAmount = request.Items != null && request.Items.Any()
                ? CalculateTotalFromItems(request.Items, targetCurrency, errors)
                : request.TotalAmount;

            if (totalAmount > 0 && Math.Abs(sumOfAmounts - totalAmount) > 0.01m)
                errors.Add($"Sum of user amounts ({sumOfAmounts}) must equal total amount ({totalAmount})");
        }

        return (errors.Count == 0, errors);
    }

    private List<UserPayment> CalculateUserPayments(Guid requestId, CreateSplitPaymentRequestDto request, string targetCurrency, out decimal totalAmount)
    {
        if (request.Users == null || !request.Users.Any())
        {
            throw new ValidationException("At least one user must be provided");
        }

        return request.SplitType == SplitType.Percentage
            ? CalculatePercentageSplit(requestId, request, targetCurrency, out totalAmount)
            : CalculateCustomSplit(requestId, request, targetCurrency, out totalAmount);
    }

    private List<UserPayment> CalculatePercentageSplit(Guid requestId, CreateSplitPaymentRequestDto request, string targetCurrency, out decimal totalAmount)
    {
        var totals = request.Users.ToDictionary(u => u.UserId, _ => 0m, StringComparer.OrdinalIgnoreCase);

        foreach (var item in request.Items ?? Enumerable.Empty<BillItemInputDto>())
        {
            var participants = request.Users
                .Where(u => !u.IsExcluded && !(u.ExcludedItemIds?.Contains(item.Id) ?? false))
                .ToList();

            if (!participants.Any())
            {
                continue; // Already validated upstream; keep the service resilient.
            }

            var totalWeight = participants.Sum(u => Math.Max(0, u.Percentage ?? 0));
            if (totalWeight <= 0)
            {
                continue;
            }

            var itemAmount = ConvertToCurrency(item.Amount, item.Currency, targetCurrency);

            decimal distributed = 0;
            for (int i = 0; i < participants.Count; i++)
            {
                var participant = participants[i];
                decimal share;
                if (i == participants.Count - 1)
                {
                    share = Math.Round(itemAmount - distributed, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    share = Math.Round(itemAmount * (Math.Max(0, participant.Percentage ?? 0) / totalWeight), 2, MidpointRounding.AwayFromZero);
                    distributed += share;
                }

                totals[participant.UserId] = Math.Round(
                    totals.GetValueOrDefault(participant.UserId) + share,
                    2,
                    MidpointRounding.AwayFromZero);
            }
        }

        totalAmount = totals.Values.Sum();

        return request.Users.Select(user => new UserPayment
        {
            Id = Guid.NewGuid(),
            SplitPaymentRequestId = requestId,
            UserId = user.UserId,
            UserName = user.UserName,
            UserEmail = user.UserEmail,
            Amount = Math.Round(totals.GetValueOrDefault(user.UserId), 2, MidpointRounding.AwayFromZero),
            Percentage = user.Percentage,
            Status = UserPaymentStatus.Pending
        }).ToList();
    }

    private List<UserPayment> CalculateCustomSplit(Guid requestId, CreateSplitPaymentRequestDto request, string targetCurrency, out decimal totalAmount)
    {
        var payments = request.Users.Select(user => new UserPayment
        {
            Id = Guid.NewGuid(),
            SplitPaymentRequestId = requestId,
            UserId = user.UserId,
            UserName = user.UserName,
            UserEmail = user.UserEmail,
            Amount = Math.Round(user.IsExcluded ? 0 : (user.Amount ?? 0), 2, MidpointRounding.AwayFromZero),
            Percentage = null,
            Status = UserPaymentStatus.Pending
        }).ToList();

        totalAmount = request.Items != null && request.Items.Any()
            ? CalculateTotalFromItems(request.Items, targetCurrency)
            : payments.Sum(p => p.Amount);

        return payments;
    }

    private decimal CalculateTotalFromItems(IEnumerable<BillItemInputDto> items, string targetCurrency, List<string>? errors = null)
    {
        decimal total = 0;

        foreach (var item in items)
        {
            try
            {
                total += ConvertToCurrency(item.Amount, item.Currency, targetCurrency);
            }
            catch (ValidationException ex)
            {
                errors?.Add(ex.Message);
            }
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    private decimal ConvertToCurrency(decimal amount, string fromCurrency, string toCurrency)
    {
        if (!CurrencyToPlnRate.TryGetValue(fromCurrency, out var fromRate))
            throw new ValidationException($"Unsupported currency: {fromCurrency}");

        if (!CurrencyToPlnRate.TryGetValue(toCurrency, out var toRate))
            throw new ValidationException($"Unsupported currency: {toCurrency}");

        var plnAmount = amount * fromRate;
        return Math.Round(plnAmount / toRate, 2, MidpointRounding.AwayFromZero);
    }

    private string ResolveFrontendUrl(string? providedBase)
    {
        var configuredUrl = _configuration["FrontendUrl"];
        var baseUrl = providedBase ?? configuredUrl ?? "http://localhost:3000";
        return baseUrl.TrimEnd('/');
    }

    private static string NormalizeCurrency(string? currency)
    {
        return string.IsNullOrWhiteSpace(currency) ? "PLN" : currency.Trim().ToUpperInvariant();
    }

    private static List<BillItemInputDto> DeserializeItems(string itemsJson)
    {
        try
        {
            return JsonSerializer.Deserialize<List<BillItemInputDto>>(itemsJson) ?? new();
        }
        catch
        {
            return new List<BillItemInputDto>();
        }
    }
}

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}
