using ProjektZespolowy.SplitPayment.DTOs;

namespace ProjektZespolowy.SplitPayment.Services;

public interface ISplitPaymentService
{
    Task<SplitPaymentResponseDto> CreateSplitPaymentAsync(CreateSplitPaymentRequestDto request);
    Task<SplitPaymentResponseDto?> GetSplitPaymentAsync(Guid requestId);
    (bool IsValid, List<string> Errors) ValidateRequest(CreateSplitPaymentRequestDto request);
}
