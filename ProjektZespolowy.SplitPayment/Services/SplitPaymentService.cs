using Microsoft.EntityFrameworkCore;
using ProjektZespolowy.SplitPayment.Data;
using ProjektZespolowy.SplitPayment.DTOs;
using ProjektZespolowy.SplitPayment.Models;

namespace ProjektZespolowy.SplitPayment.Services;

public class SplitPaymentService : ISplitPaymentService
{
    private readonly SplitPaymentDbContext _context;
    private readonly IConfiguration _configuration;

    public SplitPaymentService(SplitPaymentDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<SplitPaymentResponseDto> CreateSplitPaymentAsync(CreateSplitPaymentRequestDto request)
    {
        // Validate request
        var (isValid, errors) = ValidateRequest(request);
        if (!isValid)
        {
            throw new ValidationException(string.Join(", ", errors));
        }

        // Create split payment request entity
        var splitPaymentRequest = new SplitPaymentRequest
        {
            Id = Guid.NewGuid(),
            TotalAmount = request.TotalAmount,
            Currency = request.Currency,
            SplitType = request.SplitType,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            Status = PaymentStatus.Pending
        };

        // Calculate amounts based on split type
        var userPayments = request.SplitType == SplitType.Percentage
            ? CalculatePercentageSplit(splitPaymentRequest.Id, request)
            : CalculateCustomSplit(splitPaymentRequest.Id, request);

        splitPaymentRequest.UserPayments = userPayments;

        // Save to database
        _context.SplitPaymentRequests.Add(splitPaymentRequest);
        await _context.SaveChangesAsync();

        // Generate payment URL
        var frontendUrl = _configuration["FrontendUrl"] ?? "https://localhost:5173";
        var paymentUrl = $"{frontendUrl}/payment/{splitPaymentRequest.Id}";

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

    public async Task<SplitPaymentResponseDto?> GetSplitPaymentAsync(Guid requestId)
    {
        var splitPayment = await _context.SplitPaymentRequests
            .Include(sp => sp.UserPayments)
            .FirstOrDefaultAsync(sp => sp.Id == requestId);

        if (splitPayment == null)
            return null;

        var frontendUrl = _configuration["FrontendUrl"] ?? "https://localhost:5173";
        var paymentUrl = $"{frontendUrl}/payment/{splitPayment.Id}";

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

        // Basic validations
        if (request.TotalAmount <= 0)
            errors.Add("Total amount must be greater than 0");

        if (request.Users == null || !request.Users.Any())
            errors.Add("At least one user must be specified");

        if (string.IsNullOrWhiteSpace(request.Currency))
            errors.Add("Currency is required");

        if (request.Users != null && request.Users.Any())
        {
            // Validate user data
            for (int i = 0; i < request.Users.Count; i++)
            {
                var user = request.Users[i];
                if (string.IsNullOrWhiteSpace(user.UserId))
                    errors.Add($"User {i + 1}: UserId is required");

                if (string.IsNullOrWhiteSpace(user.UserName))
                    errors.Add($"User {i + 1}: UserName is required");

                if (string.IsNullOrWhiteSpace(user.UserEmail))
                    errors.Add($"User {i + 1}: UserEmail is required");

                // Validate based on split type
                if (request.SplitType == SplitType.Percentage)
                {
                    if (!user.Percentage.HasValue || user.Percentage.Value <= 0 || user.Percentage.Value > 100)
                        errors.Add($"User {user.UserName}: Percentage must be between 0 and 100");
                }
                else if (request.SplitType == SplitType.Custom)
                {
                    if (!user.Amount.HasValue || user.Amount.Value <= 0)
                        errors.Add($"User {user.UserName}: Amount must be greater than 0");
                }
            }

            // Validate percentage sum equals 100
            if (request.SplitType == SplitType.Percentage)
            {
                var totalPercentage = request.Users.Sum(u => u.Percentage ?? 0);
                if (Math.Abs(totalPercentage - 100) > 0.01m)
                    errors.Add($"Total percentage must equal 100 (current: {totalPercentage})");
            }

            // Validate custom amounts sum equals total amount
            if (request.SplitType == SplitType.Custom)
            {
                var sumOfAmounts = request.Users.Sum(u => u.Amount ?? 0);
                if (Math.Abs(sumOfAmounts - request.TotalAmount) > 0.01m)
                    errors.Add($"Sum of user amounts ({sumOfAmounts}) must equal total amount ({request.TotalAmount})");
            }
        }

        return (errors.Count == 0, errors);
    }

    private List<UserPayment> CalculatePercentageSplit(Guid requestId, CreateSplitPaymentRequestDto request)
    {
        var userPayments = new List<UserPayment>();
        decimal runningTotal = 0;

        for (int i = 0; i < request.Users.Count; i++)
        {
            var user = request.Users[i];
            decimal amount;

            // For the last user, calculate the remaining amount to avoid rounding errors
            if (i == request.Users.Count - 1)
            {
                amount = request.TotalAmount - runningTotal;
            }
            else
            {
                amount = Math.Round(request.TotalAmount * (user.Percentage!.Value / 100m), 2);
                runningTotal += amount;
            }

            userPayments.Add(new UserPayment
            {
                Id = Guid.NewGuid(),
                SplitPaymentRequestId = requestId,
                UserId = user.UserId,
                UserName = user.UserName,
                UserEmail = user.UserEmail,
                Amount = amount,
                Percentage = user.Percentage,
                Status = UserPaymentStatus.Pending
            });
        }

        return userPayments;
    }

    private List<UserPayment> CalculateCustomSplit(Guid requestId, CreateSplitPaymentRequestDto request)
    {
        return request.Users.Select(user => new UserPayment
        {
            Id = Guid.NewGuid(),
            SplitPaymentRequestId = requestId,
            UserId = user.UserId,
            UserName = user.UserName,
            UserEmail = user.UserEmail,
            Amount = user.Amount!.Value,
            Percentage = null,
            Status = UserPaymentStatus.Pending
        }).ToList();
    }
}

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}
