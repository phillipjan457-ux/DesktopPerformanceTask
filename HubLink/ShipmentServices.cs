using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace HubLink;

public sealed record Shipment(string TrackingNumber, string Origin, string Destination, string Status, DateTimeOffset LastUpdatedUtc)
{
    public string Updated => LastUpdatedUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}

internal static class ShipmentService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(5) };
    internal static readonly string[] Statuses = ["Pending", "InTransit", "Delivered", "Exception"];

    internal static async Task<Shipment[]> LoadAsync(string template, string branch)
    {
        if (string.IsNullOrWhiteSpace(branch) || !template.Contains("{branch}", StringComparison.Ordinal) ||
            !Uri.TryCreate(template.Replace("{branch}", Uri.EscapeDataString(branch.Trim())), UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https"))
            throw new InvalidDataException("Set an HTTP or HTTPS request URL containing {branch}, and enter a branch ID.");

        using var response = await Client.GetAsync(uri);
        if (!response.IsSuccessStatusCode)
            throw new InvalidDataException($"Shipment service returned HTTP {(int)response.StatusCode}. Retry when the service is available.");

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        var root = json.RootElement;
        if (!MatchesBranch(root, branch.Trim()) ||
            !root.TryGetProperty("shipments", out var list) || list.ValueKind != JsonValueKind.Array)
            throw new JsonException();

        var trackingNumbers = new HashSet<string>(StringComparer.Ordinal);

        return list.EnumerateArray().Select(row =>
        {
            string Field(string name) =>
                row.ValueKind == JsonValueKind.Object && row.TryGetProperty(name, out var value) &&
                value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
                    ? value.GetString()! : throw new JsonException();
            if (!MatchesBranch(row, branch.Trim()) || !trackingNumbers.Add(Field("trackingNumber")))
                throw new JsonException();
            var status = Field("status");
            var canonical = Statuses.FirstOrDefault(value => value.Equals(status, StringComparison.Ordinal))
                ?? throw new JsonException();
            if (!DateTimeOffset.TryParse(Field("lastUpdatedUtc"), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var updated))
                throw new JsonException();
            return new Shipment(Field("trackingNumber"), Field("origin"), Field("destination"), canonical, updated);
        }).ToArray();
    }

    private static bool MatchesBranch(JsonElement element, string branch) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty("branchCode", out var code) &&
        code.ValueKind == JsonValueKind.String && code.GetString() == branch;
}

public static class ShipmentCsv
{
    public static async Task WriteAsync(Stream output, IReadOnlyCollection<Shipment> rows)
    {
        await using var writer = new StreamWriter(output, new UTF8Encoding(false), leaveOpen: true) { NewLine = "\r\n" };
        await writer.WriteLineAsync("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc");
        foreach (var row in rows)
            await writer.WriteLineAsync(string.Join(",", new[] { row.TrackingNumber, row.Origin, row.Destination,
                row.Status, row.LastUpdatedUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture) }.Select(Escape)));
    }

    private static string Escape(string value) => value.IndexOfAny([',', '"', '\r', '\n']) < 0
        ? value : "\"" + value.Replace("\"", "\"\"") + "\"";
}
