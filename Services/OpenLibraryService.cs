using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Bookself.DTOs;
using Bookself.Services.Interfaces;
using Bookself.Entities.Enums;

namespace Bookself.Services;

public class OpenLibraryService(HttpClient httpClient, ILogger<OpenLibraryService> logger) : IBookProvider
{
    public bool IsFallback => false;
    public int Priority => 3;
    public BookSource Source => BookSource.OpenLibrary;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var requestUri = $"https://openlibrary.org/isbn/{isbn}.json";
        logger.LogInformation("Calling Open Library API: {RequestUri}", requestUri);

        using var response = await httpClient.GetAsync(requestUri);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            logger.LogError("Open Library API error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
            throw new HttpRequestException("Open Library API is currently unavailable or returned an error.");
        }
        
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        var authors = await ResolveAuthorsAsync(root);

        var dto = new IsbnBookDetailsDto
        {
            Isbn = isbn,
            Title =
                root.TryGetProperty("title", out var title) ? title.GetString() ?? "Unknown Title" : "Unknown Title",
            Authors = authors,
            YearPublished = root.TryGetProperty("publish_date", out var pubDate)
                ? ParsePublishedDateYear(pubDate.GetString())
                : null,
            Publisher = root.TryGetProperty("publishers", out var publishers) && publishers.ValueKind == JsonValueKind.Array && publishers.GetArrayLength() > 0
                ? publishers[0].GetString()
                : null,
            Description = ParseDescription(root),
            Language = ParseLanguage(root),
            CoverUrl = ParseCoverUrl(root)
        };
        
        return dto;
    }

    public async Task<IEnumerable<string>> SearchIsbnsByTitleAsync(string title)
    {
        var requestUri = $"https://openlibrary.org/search.json?title={Uri.EscapeDataString(title)}&limit=20&fields=isbn";
        logger.LogInformation("Calling Open Library API for title: {RequestUri}", requestUri);
        
        using var response = await httpClient.GetAsync(requestUri);
        if (!response.IsSuccessStatusCode)
        {
            return Enumerable.Empty<string>();
        }
        
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("docs", out var docs) || docs.ValueKind != JsonValueKind.Array || docs.GetArrayLength() == 0)
        {
            return Enumerable.Empty<string>();
        }

        var isbns = new List<string>();

        foreach (var doc in docs.EnumerateArray())
        {
            if (doc.TryGetProperty("isbn", out var isbnProp) && isbnProp.ValueKind == JsonValueKind.Array && isbnProp.GetArrayLength() > 0)
            {
                foreach (var item in isbnProp.EnumerateArray())
                {
                    var val = item.GetString()?.Trim().Replace("-", "");
                    if (string.IsNullOrWhiteSpace(val)) continue;

                    if (val.Length == 10 || val.Length == 13)
                    {
                        isbns.Add(val);
                    }
                }
            }
        }

        return isbns.Distinct();
    }

    private async Task<List<string>> ResolveAuthorsAsync(JsonElement root)
    {
        var authors = new List<string>();

        if (!root.TryGetProperty("authors", out var authorsArray) || authorsArray.ValueKind != JsonValueKind.Array)
        {
            return authors;
        }
        
        var authorKeys = authorsArray.EnumerateArray()
            .Where(a => a.TryGetProperty("key", out _))
            .Select(a => a.GetProperty("key").GetString())
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Cast<string>()
            .ToList();
        
        if (authorKeys.Count == 0) return authors;

        var resolveTasks = authorKeys.Select(async key =>
        {
            try
            {
                using var response = await httpClient.GetAsync($"https://openlibrary.org{key}.json");
                if (!response.IsSuccessStatusCode) return null;

                var content = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(content);

                return doc.RootElement.TryGetProperty("name", out var name) ? name.GetString() : null;
            }
            catch (HttpRequestException)
            {
                return null;
            }
        });

        var resolvedNames = await Task.WhenAll(resolveTasks);
        
        authors.AddRange(resolvedNames.Where(n => !string.IsNullOrWhiteSpace(n))!);
        
        return authors;
    }

    private string? ParseDescription(JsonElement root)
    {
        if (!root.TryGetProperty("description", out var description)) return null;

        if (description.ValueKind == JsonValueKind.String)
        {
            return description.GetString();
        }

        if (description.ValueKind == JsonValueKind.Object && description.TryGetProperty("value", out var value))
        {
            return value.GetString();
        }

        return null;
    }

    private string? ParseLanguage(JsonElement root)
    {
        if (!root.TryGetProperty("languages", out var languages) || languages.ValueKind != JsonValueKind.Array || languages.GetArrayLength() == 0)
        {
            return null;
        }

        if (!languages[0].TryGetProperty("key", out var langKey)) return null;
        
        return langKey.GetString()?.Split('/').LastOrDefault();
    }

    private string? ParseCoverUrl(JsonElement root)
    {
        if (!root.TryGetProperty("covers", out var covers) || covers.ValueKind != JsonValueKind.Array || covers.GetArrayLength() == 0)
        {
            return null;
        }

        var coverId = covers[0].GetInt32();

        return $"https://covers.openlibrary.org/b/id/{coverId}-L.jpg";
    }
    
    private int? ParsePublishedDateYear(string? publishedDate)
    {
        if (string.IsNullOrWhiteSpace(publishedDate)) return null;
        var match = Regex.Match(publishedDate, @"\d{4}");
        if (match.Success && int.TryParse(match.Value, out int year)) return year;
        return null;
    }
}