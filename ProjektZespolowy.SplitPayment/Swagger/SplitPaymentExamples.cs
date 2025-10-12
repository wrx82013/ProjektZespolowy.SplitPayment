using ProjektZespolowy.SplitPayment.DTOs;
using ProjektZespolowy.SplitPayment.Models;
using Swashbuckle.AspNetCore.Filters;

namespace ProjektZespolowy.SplitPayment.Swagger;

/// <summary>
/// Przykład 1: Podział procentowy - Kolacja w restauracji
/// </summary>
public class PercentageSplitExample : IExamplesProvider<CreateSplitPaymentRequestDto>
{
    public CreateSplitPaymentRequestDto GetExamples()
    {
        return new CreateSplitPaymentRequestDto
        {
            TotalAmount = 100.00m,
            Currency = "PLN",
            SplitType = SplitType.Percentage,
            Description = "Kolacja w restauracji - dzielimy po równo z małymi różnicami",
            Users = new List<UserPaymentInputDto>
            {
                new UserPaymentInputDto
                {
                    UserId = "user-001",
                    UserName = "Maciej",
                    UserEmail = "maciej@example.com",
                    Percentage = 40.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-002",
                    UserName = "Grzegorz",
                    UserEmail = "grzegorz@example.com",
                    Percentage = 35.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-003",
                    UserName = "Karol",
                    UserEmail = "karol@example.com",
                    Percentage = 25.00m
                }
            }
        };
    }
}

/// <summary>
/// Przykład 2: Podział niestandardowy - Zakupy spożywcze
/// </summary>
public class CustomSplitExample : IExamplesProvider<CreateSplitPaymentRequestDto>
{
    public CreateSplitPaymentRequestDto GetExamples()
    {
        return new CreateSplitPaymentRequestDto
        {
            TotalAmount = 26.38m,
            Currency = "PLN",
            SplitType = SplitType.Custom,
            Description = "Zakupy spożywcze - każdy płaci za swoje produkty",
            Users = new List<UserPaymentInputDto>
            {
                new UserPaymentInputDto
                {
                    UserId = "user-001",
                    UserName = "Maciej",
                    UserEmail = "maciej@example.com",
                    Amount = 10.39m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-002",
                    UserName = "Grzegorz",
                    UserEmail = "grzegorz@example.com",
                    Amount = 9.99m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-003",
                    UserName = "Karol",
                    UserEmail = "karol@example.com",
                    Amount = 6.00m
                }
            }
        };
    }
}

/// <summary>
/// Przykład 3: Podział procentowy - 50/50
/// </summary>
public class FiftyFiftySplitExample : IExamplesProvider<CreateSplitPaymentRequestDto>
{
    public CreateSplitPaymentRequestDto GetExamples()
    {
        return new CreateSplitPaymentRequestDto
        {
            TotalAmount = 200.00m,
            Currency = "PLN",
            SplitType = SplitType.Percentage,
            Description = "Wyjście do kina - dzielimy po połowie",
            Users = new List<UserPaymentInputDto>
            {
                new UserPaymentInputDto
                {
                    UserId = "user-001",
                    UserName = "Anna",
                    UserEmail = "anna@example.com",
                    Percentage = 50.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-002",
                    UserName = "Piotr",
                    UserEmail = "piotr@example.com",
                    Percentage = 50.00m
                }
            }
        };
    }
}

/// <summary>
/// Przykład 4: Podział niestandardowy - Prezent grupowy
/// </summary>
public class GroupGiftSplitExample : IExamplesProvider<CreateSplitPaymentRequestDto>
{
    public CreateSplitPaymentRequestDto GetExamples()
    {
        return new CreateSplitPaymentRequestDto
        {
            TotalAmount = 350.00m,
            Currency = "PLN",
            SplitType = SplitType.Custom,
            Description = "Prezent urodzinowy dla Tomka - każdy daje ile może",
            Users = new List<UserPaymentInputDto>
            {
                new UserPaymentInputDto
                {
                    UserId = "user-001",
                    UserName = "Maciej",
                    UserEmail = "maciej@example.com",
                    Amount = 100.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-002",
                    UserName = "Grzegorz",
                    UserEmail = "grzegorz@example.com",
                    Amount = 100.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-003",
                    UserName = "Karol",
                    UserEmail = "karol@example.com",
                    Amount = 75.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-004",
                    UserName = "Ola",
                    UserEmail = "ola@example.com",
                    Amount = 50.00m
                },
                new UserPaymentInputDto
                {
                    UserId = "user-005",
                    UserName = "Ania",
                    UserEmail = "ania@example.com",
                    Amount = 25.00m
                }
            }
        };
    }
}

/// <summary>
/// Przykład odpowiedzi sukcesu
/// </summary>
public class SplitPaymentResponseExample : IExamplesProvider<SplitPaymentResponseDto>
{
    public SplitPaymentResponseDto GetExamples()
    {
        return new SplitPaymentResponseDto
        {
            RequestId = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
            TotalAmount = 100.00m,
            Currency = "PLN",
            SplitType = SplitType.Percentage,
            Description = "Kolacja w restauracji - dzielimy po równo z małymi różnicami",
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            PaymentUrl = "https://localhost:5173/payment/3fa85f64-5717-4562-b3fc-2c963f66afa6",
            UserPayments = new List<UserPaymentDto>
            {
                new UserPaymentDto
                {
                    Id = Guid.NewGuid(),
                    UserId = "user-001",
                    UserName = "Maciej",
                    UserEmail = "maciej@example.com",
                    Amount = 40.00m,
                    Percentage = 40.00m,
                    Status = UserPaymentStatus.Pending
                },
                new UserPaymentDto
                {
                    Id = Guid.NewGuid(),
                    UserId = "user-002",
                    UserName = "Grzegorz",
                    UserEmail = "grzegorz@example.com",
                    Amount = 35.00m,
                    Percentage = 35.00m,
                    Status = UserPaymentStatus.Pending
                },
                new UserPaymentDto
                {
                    Id = Guid.NewGuid(),
                    UserId = "user-003",
                    UserName = "Karol",
                    UserEmail = "karol@example.com",
                    Amount = 25.00m,
                    Percentage = 25.00m,
                    Status = UserPaymentStatus.Pending
                }
            }
        };
    }
}

/// <summary>
/// Przykład błędu walidacji
/// </summary>
public class ValidationErrorExample : IExamplesProvider<ValidationErrorResponse>
{
    public ValidationErrorResponse GetExamples()
    {
        return new ValidationErrorResponse
        {
            Message = "Validation failed",
            Errors = new List<string>
            {
                "Total percentage must equal 100 (current: 95)",
                "User 2: UserEmail is required",
                "Total amount must be greater than 0"
            }
        };
    }
}
