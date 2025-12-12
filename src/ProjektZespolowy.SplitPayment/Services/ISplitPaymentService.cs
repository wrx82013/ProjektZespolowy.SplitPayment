using ProjektZespolowy.SplitPayment.DTOs;

namespace ProjektZespolowy.SplitPayment.Services;

public interface ISplitPaymentService
{
    Task<SplitPaymentResponseDto> CreateSplitPaymentAsync(CreateSplitPaymentRequestDto request, string? frontendBaseUrl = null);
    Task<SplitPaymentResponseDto?> GetSplitPaymentAsync(Guid requestId, string? frontendBaseUrl = null);
    (bool IsValid, List<string> Errors) ValidateRequest(CreateSplitPaymentRequestDto request);
}
