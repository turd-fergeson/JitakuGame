using System.Text;
using System.Text.Json;

namespace Jitaku.Tools.SrdFetch;

/// <summary>
/// Pulls SRD content from the Open5e API and caches it as JSON for the Unity importer.
///
/// Licensing note: Open5e's "wotc-srd" document is SRD 5.1, which Wizards released under
/// CC-BY-4.0. The attribution in NOTICE names SRD 5.2. Both are CC-BY-4.0 and the mechanics
/// this project uses are common to both, but if you want to claim 5.2 specifically, check
/// anything you ship against the 5.2 document rather than assuming parity.
/// </summary>
internal static class Program
{
    private const string BaseUrl = "https://api.open5e.com/v1";
    private const string SrdDocumentSlug = "wotc-srd";

    private static readonly (string Endpoint, string FileName)[] Targets =
    {
        ("spells", "spells.json"),
        ("monsters", "monsters.json"),
        ("conditions", "conditions.json"),
        ("magicitems", "magicitems.json"),
        ("weapons", "weapons.json"),
        ("armor", "armor.json")
    };

    private static async Task<int> Main(string[] args)
    {
        var outputDirectory = args.Length > 0
            ? args[0]
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Data", "Raw"));

        Directory.CreateDirectory(outputDirectory);
        Console.WriteLine($"Caching SRD content to {outputDirectory}");

        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Add("User-Agent", "Jitaku-Game-SrdFetch/1.0");

        var failures = 0;

        foreach (var (endpoint, fileName) in Targets)
        {
            try
            {
                var items = await FetchAllPagesAsync(client, endpoint);
                var path = Path.Combine(outputDirectory, fileName);
                await File.WriteAllTextAsync(path, Wrap(endpoint, items), Encoding.UTF8);
                Console.WriteLine($"  {endpoint,-12} {items.Count,4} records -> {fileName}");
            }
            catch (Exception exception)
            {
                failures++;
                Console.Error.WriteLine($"  {endpoint,-12} FAILED: {exception.Message}");
            }
        }

        Console.WriteLine(failures == 0
            ? "Done. Now run Jitaku -> Import SRD Content in Unity."
            : $"Done with {failures} endpoint failure(s).");

        return failures == 0 ? 0 : 1;
    }

    private static async Task<List<JsonElement>> FetchAllPagesAsync(HttpClient client, string endpoint)
    {
        var results = new List<JsonElement>();
        var url = $"{BaseUrl}/{endpoint}/?document__slug={SrdDocumentSlug}&limit=100";

        while (!string.IsNullOrEmpty(url))
        {
            using var response = await client.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.TryGetProperty("results", out var pageResults))
            {
                foreach (var item in pageResults.EnumerateArray())
                {
                    // Clone, because the JsonDocument backing these elements is disposed per page.
                    results.Add(item.Clone());
                }
            }

            url = root.TryGetProperty("next", out var next) && next.ValueKind == JsonValueKind.String
                ? next.GetString()
                : null;
        }

        return results;
    }

    private static string Wrap(string endpoint, List<JsonElement> items)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteString("source", $"{BaseUrl}/{endpoint}/?document__slug={SrdDocumentSlug}");
            writer.WriteString("fetchedAtUtc", DateTime.UtcNow.ToString("O"));
            writer.WriteNumber("count", items.Count);
            writer.WritePropertyName("results");
            writer.WriteStartArray();

            foreach (var item in items)
            {
                item.WriteTo(writer);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
