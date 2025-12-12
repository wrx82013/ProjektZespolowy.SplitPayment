using Microsoft.AspNetCore.Mvc;
using ProjektZespolowy.SplitPayment.DTOs;
using ProjektZespolowy.SplitPayment.Services;
using ProjektZespolowy.SplitPayment.Swagger;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace ProjektZespolowy.SplitPayment.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SplitPaymentController : ControllerBase
{
    private readonly ISplitPaymentService _splitPaymentService;
    private readonly ILogger<SplitPaymentController> _logger;
    private readonly IConfiguration _configuration;

    public SplitPaymentController(
        ISplitPaymentService splitPaymentService,
        ILogger<SplitPaymentController> logger,
        IConfiguration configuration)
    {
        _splitPaymentService = splitPaymentService;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Tworzy nowy split payment
    /// </summary>
    /// <remarks>
    /// Endpoint do tworzenia nowych transakcji split payment.
    ///
    /// ## Dwa tryby działania:
    ///
    /// ### 1. Podział Procentowy (SplitType = 0)
    /// System automatycznie kalkuluje kwoty na podstawie procentów.
    /// - Suma procentów MUSI wynosić dokładnie 100%
    /// - Każdy użytkownik musi mieć wypełnione pole `percentage`
    /// - Pole `amount` jest ignorowane
    ///
    /// **Przykład:** 100 zł podzielone 40%, 35%, 25% → 40 zł, 35 zł, 25 zł
    ///
    /// ### 2. Podział Niestandardowy (SplitType = 1)
    /// Użytkownik samodzielnie określa dokładne kwoty.
    /// - Suma kwot MUSI równać się `totalAmount`
    /// - Każdy użytkownik musi mieć wypełnione pole `amount`
    /// - Pole `percentage` jest ignorowane
    ///
    /// **Przykład:** Maciej 10.39 zł + Grzegorz 9.99 zł + Karol 6.00 zł = 26.38 zł
    ///
    /// ## Odpowiedź:
    /// - Zawiera pełne szczegóły transakcji
    /// - Wyliczone kwoty dla każdego użytkownika
    /// - URL do frontendu w formacie: `{FrontendUrl}/payment/{requestId}`
    ///
    /// ## Testowanie:
    /// Użyj przycisków "Try it out" i wybierz jeden z gotowych przykładów z listy rozwijanej!
    /// </remarks>
    /// <param name="request">Dane split payment z listą użytkowników i kwotami/procentami</param>
    /// <returns>Utworzony split payment z URL do płatności</returns>
    /// <response code="201">Split payment został pomyślnie utworzony</response>
    /// <response code="400">Błąd walidacji - sprawdź wymagania dla wybranego typu podziału</response>
    /// <response code="500">Wewnętrzny błąd serwera</response>
    [HttpPost]
    [SwaggerOperation(
        Summary = "Utwórz split payment",
        Description = "Tworzy nową transakcję split payment z podziałem procentowym lub niestandardowym",
        OperationId = "CreateSplitPayment",
        Tags = new[] { "Split Payment" })]
    [SwaggerRequestExample(typeof(CreateSplitPaymentRequestDto), typeof(PercentageSplitExample))]
    [SwaggerResponseExample(StatusCodes.Status201Created, typeof(SplitPaymentResponseExample))]
    [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ValidationErrorExample))]
    [ProducesResponseType(typeof(SplitPaymentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<SplitPaymentResponseDto>> CreateSplitPayment(
        [FromBody] CreateSplitPaymentRequestDto request)
    {
        try
        {
            _logger.LogInformation(
                "Creating split payment - Total: {TotalAmount} {Currency}, Type: {SplitType}, Users: {UserCount}",
                request.TotalAmount,
                request.Currency,
                request.SplitType,
                request.Users?.Count ?? 0);

            var result = await _splitPaymentService.CreateSplitPaymentAsync(request, ResolveFrontendUrl());

            _logger.LogInformation(
                "Split payment created successfully - RequestId: {RequestId}, PaymentUrl: {PaymentUrl}",
                result.RequestId,
                result.PaymentUrl);

            return CreatedAtAction(
                nameof(GetSplitPayment),
                new { id = result.RequestId },
                result);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("Validation failed: {Message}", ex.Message);

            return BadRequest(new ValidationErrorResponse
            {
                Message = "Validation failed",
                Errors = ex.Message.Split(", ").ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating split payment");
            return StatusCode(500, "An error occurred while creating the split payment");
        }
    }

    /// <summary>
    /// Pobiera szczegóły split payment po ID
    /// </summary>
    /// <remarks>
    /// Zwraca pełne informacje o transakcji split payment.
    ///
    /// **Zawiera:**
    /// - Wszystkie dane transakcji
    /// - Listę użytkowników z wyliczonymi kwotami
    /// - Status płatności
    /// - URL do frontendu
    /// </remarks>
    /// <param name="id">Unikalny identyfikator split payment (GUID)</param>
    /// <returns>Szczegóły split payment</returns>
    /// <response code="200">Zwrócono szczegóły split payment</response>
    /// <response code="404">Split payment o podanym ID nie został znaleziony</response>
    /// <response code="500">Wewnętrzny błąd serwera</response>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(
        Summary = "Pobierz split payment",
        Description = "Pobiera szczegóły istniejącego split payment po ID",
        OperationId = "GetSplitPayment",
        Tags = new[] { "Split Payment" })]
    [SwaggerResponseExample(StatusCodes.Status200OK, typeof(SplitPaymentResponseExample))]
    [ProducesResponseType(typeof(SplitPaymentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<SplitPaymentResponseDto>> GetSplitPayment(Guid id)
    {
        try
        {
            _logger.LogInformation("Getting split payment - RequestId: {RequestId}", id);

            var result = await _splitPaymentService.GetSplitPaymentAsync(id, ResolveFrontendUrl());

            if (result == null)
            {
                _logger.LogWarning("Split payment not found - RequestId: {RequestId}", id);
                return NotFound(new { message = "Failed to get split payment" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting split payment - RequestId: {RequestId}", id);
            return StatusCode(500, "An error occurred while retrieving the split payment");
        }
    }

    /// <summary>
    /// Waliduje split payment bez zapisywania do bazy
    /// </summary>
    /// <remarks>
    /// Endpoint pomocniczy do weryfikacji danych przed właściwym utworzeniem split payment.
    ///
    /// **Użycie:**
    /// - Testowanie danych przed wysłaniem głównego requesta
    /// - Walidacja po stronie frontendu
    /// - Debugging problemów z danymi
    ///
    /// **Sprawdza:**
    /// - Poprawność sum procentów/kwot
    /// - Kompletność danych użytkowników
    /// - Zgodność z regułami biznesowymi
    ///
    /// **Nie tworzy** żadnych rekordów w bazie danych!
    /// </remarks>
    /// <param name="request">Dane split payment do walidacji</param>
    /// <returns>Wynik walidacji lub lista błędów</returns>
    /// <response code="200">Dane są poprawne</response>
    /// <response code="400">Znaleziono błędy walidacji</response>
    /// <response code="500">Wewnętrzny błąd serwera</response>
    [HttpPost("validate")]
    [SwaggerOperation(
        Summary = "Waliduj split payment",
        Description = "Sprawdza poprawność danych split payment bez zapisywania do bazy",
        OperationId = "ValidateSplitPayment",
        Tags = new[] { "Split Payment" })]
    [SwaggerRequestExample(typeof(CreateSplitPaymentRequestDto), typeof(CustomSplitExample))]
    [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ValidationErrorExample))]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public ActionResult ValidateSplitPayment([FromBody] CreateSplitPaymentRequestDto request)
    {
        try
        {
            var (isValid, errors) = _splitPaymentService.ValidateRequest(request);

            if (!isValid)
            {
                return BadRequest(new ValidationErrorResponse
                {
                    Message = "Validation failed",
                    Errors = errors
                });
            }

            return Ok(new { message = "Request is valid", isValid = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating split payment");
            return StatusCode(500, "An error occurred while validating the split payment");
        }
    }

    private string ResolveFrontendUrl()
    {
        var headerUrl = Request.Headers["X-Frontend-Url"].FirstOrDefault();
        var originUrl = Request.Headers["Origin"].FirstOrDefault();
        var configuredUrl = _configuration["FrontendUrl"];
        var hostUrl = Request.Host.HasValue ? $"{Request.Scheme}://{Request.Host}" : null;

        var baseUrl = headerUrl ?? originUrl ?? configuredUrl ?? hostUrl ?? "http://localhost:3000";
        return baseUrl.TrimEnd('/');
    }
}
