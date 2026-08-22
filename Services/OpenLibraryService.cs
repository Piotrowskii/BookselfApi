using System.Text.Json;
using System.Text.RegularExpressions;
using Bookself.DTOs;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class OpenLibraryService(HttpClient httpClient, ILogger<OpenLibraryService> logger) : IBookProvider
{
    public bool IsFallback => false;
    public int Priority => 3;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var requestUri = $"https://openlibrary.org/api/books?bibkeys=ISBN:{isbn}&format=json&jscmd=data";
        logger.LogInformation("Calling Open Library API: {RequestUri}", requestUri);

        var response = await httpClient.GetAsync(requestUri);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            logger.LogError("Open Library API error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
            throw new HttpRequestException("Open Library API is currently unavailable or returned an error.");
        }
        
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
        var key = $"ISBN:{isbn}";

        if (!root.TryGetProperty(key, out var bookData))
        {
            return null;
        }
        
        var dto = new IsbnBookDetailsDto
        {
            Isbn = isbn,
            Title = bookData.TryGetProperty("title", out var title) ? title.GetString() ?? "Unknown Title" : "Unknown Title",
            Authors = new List<string>(),
            YearPublished = bookData.TryGetProperty("publish_date", out var pubDate) ? ParsePublishedDateYear(pubDate.GetString()) : null,
            Publisher = bookData.TryGetProperty("publishers", out var pubs) && pubs.GetArrayLength() > 0 && pubs[0].TryGetProperty("name", out var pName) ? pName.GetString() : null,
            CoverUrl = bookData.TryGetProperty("cover", out var cover) && cover.TryGetProperty("large", out var cLarge) ? cLarge.GetString() : null
        };

        if (bookData.TryGetProperty("authors", out var authorsArray))
        {
            foreach (var author in authorsArray.EnumerateArray())
            {
                if (author.TryGetProperty("name", out var name))
                {
                    var authorName = name.GetString();
                    if (!string.IsNullOrWhiteSpace(authorName)) dto.Authors.Add(authorName);
                }
            }
        }

        return dto;
    }

    public async Task<IEnumerable<string>> SearchIsbnsByTitleAsync(string title)
    {
        var requestUri = $"https://openlibrary.org/search.json?title={Uri.EscapeDataString(title)}&limit=20&fields=isbn";
        logger.LogInformation("Calling Open Library API for title: {RequestUri}", requestUri);
        
        var response = await httpClient.GetAsync(requestUri);
        if (!response.IsSuccessStatusCode)
        {
            return Enumerable.Empty<string>();
        }
        
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("docs", out var docs) || docs.GetArrayLength() == 0)
        {
            return Enumerable.Empty<string>();
        }

        var isbns = new List<string>();

        foreach (var doc in docs.EnumerateArray())
        {
            if (doc.TryGetProperty("isbn", out var isbnProp) && isbnProp.GetArrayLength() > 0)
            {
                string? bestIsbn = null;
                foreach (var item in isbnProp.EnumerateArray())
                {
                    var val = item.GetString()?.Trim();
                    if (string.IsNullOrWhiteSpace(val)) continue;

                    // Prioritize ISBN-13
                    if (val.Length == 13)
                    {
                        bestIsbn = val;
                        break;
                    }
                    
                    // If ISBN-13 is missing (e.g. books released before 2007) use ISBN-10
                    if (val.Length == 10 && bestIsbn == null)
                    {
                        bestIsbn = val;
                    }
                }
                if (bestIsbn != null) isbns.Add(bestIsbn);
            }
        }

        return isbns.Distinct();
    }

    private int? ParsePublishedDateYear(string? publishedDate)
    {
        if (string.IsNullOrWhiteSpace(publishedDate)) return null;
        var match = Regex.Match(publishedDate, @"\d{4}");
        if (match.Success && int.TryParse(match.Value, out int year)) return year;
        return null;
    }
}