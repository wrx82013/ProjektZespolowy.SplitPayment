using System;
using System.Text.RegularExpressions;

namespace ProjektZespolowy.SplitPayment.DTOs;

public class ReceiptRecognitionResponse
{
    public List<BillItemInputDto> Items { get; set; } = new();
    public decimal Total { get; set; }
    public string Currency { get; set; } = "PLN";
    public string? SourceHint { get; set; }
}

public static class ReceiptRecognitionParser
{
    private static readonly Regex LineRegex =
        new(@"(?<name>.+?)\s+(?<amount>\d+[.,]?\d{0,2})", RegexOptions.Multiline | RegexOptions.Compiled);

    public static List<BillItemInputDto> Parse(string payload, string currency)
    {
        var items = new List<BillItemInputDto>();
        if (string.IsNullOrWhiteSpace(payload))
        {
            return items;
        }

        var lines = payload.Split('\n', '\r');
        int fallbackIndex = 1;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            var match = LineRegex.Match(trimmed);
            if (!match.Success)
            {
                continue;
            }

            var rawAmount = match.Groups["amount"].Value.Replace(",", ".");
            if (!decimal.TryParse(rawAmount, out var amount) || amount <= 0)
            {
                continue;
            }

            var name = match.Groups["name"].Value.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                name = $"Item {fallbackIndex}";
            }

            items.Add(new BillItemInputDto
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero),
                Currency = currency
            });

            fallbackIndex++;
        }

        return items;
    }
}
