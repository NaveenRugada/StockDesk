using System.IO;
using System.Text.Json;

namespace StockDesk.Services;

/// <summary>The seller's details printed on invoices. Edit business.json to change them.</summary>
public record BusinessProfile(string Name, string Address, string Email, decimal DefaultTaxPercent)
{
    public static BusinessProfile Load(string path) =>
        JsonSerializer.Deserialize<BusinessProfile>(File.ReadAllText(path))
        ?? throw new InvalidDataException($"{path} is empty.");
}
