using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjektZespolowy.SplitPayment.DTOs;
using Swashbuckle.AspNetCore.Annotations;

namespace ProjektZespolowy.SplitPayment.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ReceiptController : ControllerBase
{
    /// <summary>
    /// Model przesyłania pliku rachunku w formacie multipart/form-data
    /// </summary>
    public class ReceiptUploadRequest
    {
        /// <summary>
        /// Plik rachunku (zdjęcie, PDF lub tekst OCR)
        /// </summary>
        [FromForm(Name = "receipt")]
        public IFormFile? Receipt { get; set; }
    }

    /// <summary>
    /// Rozpoznaj pozycje z przesłanego rachunku
    /// </summary>
    /// <remarks>
    /// ## 📸 Jak używać tego endpointu:
    /// 
    /// 1. **Wybierz plik rachunku** - może to być:
    ///    - Zdjęcie rachunku (JPG, PNG)
    ///    - Skan w formacie PDF
    ///    - Plik tekstowy (.txt) z wcześniej przetworzonymi danymi OCR
    /// 
    /// 2. **Prześlij plik** używając pola `receipt` w formularzu multipart/form-data
    /// 
    /// 3. **Otrzymasz odpowiedź** z listą rozpoznanych pozycji rachunku
    /// 
    /// ## 💡 Przykładowy format pliku tekstowego:
    /// ```
    /// Pizza Margherita 25.50
    /// Coca Cola 0.5L 8.00
    /// Frytki 12.00
    /// ```
    /// 
    /// ## ✅ Odpowiedź zawiera:
    /// - `items` - lista pozycji z nazwą, kwotą i walutą
    /// - `total` - suma wszystkich pozycji
    /// - `currency` - waluta (domyślnie PLN)
    /// - `sourceHint` - nazwa przesłanego pliku
    /// 
    /// ## 📝 Uwaga:
    /// Jeśli nie uda się rozpoznać pozycji z pliku, system zwróci przykładowe pozycje demonstracyjne.
    /// Docelowo endpoint wspiera integrację z zewnętrznymi serwisami OCR.
    /// </remarks>
    /// <param name="request">Formularz z plikiem rachunku</param>
    /// <returns>Lista rozpoznanych pozycji z rachunku</returns>
    /// <response code="200">Pomyślnie rozpoznano rachunek - zwrócono listę pozycji</response>
    /// <response code="400">Brak pliku lub nieprawidłowy format</response>
    /// <response code="500">Błąd przetwarzania pliku</response>
    [HttpPost("recognize")]
    [Consumes("multipart/form-data")]
    [SwaggerOperation(
        Summary = "Rozpoznaj pozycje z rachunku",
        Description = "Prześlij zdjęcie/skan rachunku i otrzymaj listę rozpoznanych pozycji do podziału kosztów",
        OperationId = "RecognizeReceipt",
        Tags = new[] { "Receipt Recognition" })]
    [ProducesResponseType(typeof(ReceiptRecognitionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ReceiptRecognitionResponse>> Recognize([FromForm] ReceiptUploadRequest request)
    {
        var receipt = request.Receipt;

        if (receipt == null || receipt.Length == 0)
        {
            return BadRequest(new { message = "Receipt file is required" });
        }

        try
        {
            var currency = "PLN";
            var items = new List<BillItemInputDto>();

            // Try to treat the payload as text first (supports txt/ocr pre-processed files)
            if (receipt.ContentType.StartsWith("text", StringComparison.OrdinalIgnoreCase))
            {
                using var reader = new StreamReader(receipt.OpenReadStream());
                var payload = await reader.ReadToEndAsync();
                items = ReceiptRecognitionParser.Parse(payload, currency);
            }

            // Fallback demo items when we cannot extract anything meaningful
            if (items.Count == 0)
            {
                items = new List<BillItemInputDto>
                {
                    new()
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Name = "Item A",
                        Amount = 25.50m,
                        Currency = currency
                    },
                    new()
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Name = "Item B",
                        Amount = 14.25m,
                        Currency = currency
                    }
                };
            }

            var response = new ReceiptRecognitionResponse
            {
                Items = items,
                Total = Math.Round(items.Sum(i => i.Amount), 2, MidpointRounding.AwayFromZero),
                Currency = currency,
                SourceHint = receipt.FileName
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to process receipt", detail = ex.Message });
        }
    }
}
