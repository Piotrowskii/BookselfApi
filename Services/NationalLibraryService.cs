using System.Text.Json;
using System.Text.RegularExpressions;
using Bookself.Services.Interfaces;
using Bookself.DTOs;
using Bookself.Entities.Enums;
using Bookself.Helpers;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class NationalLibraryService(HttpClient httpClient, ILogger<NationalLibraryService> logger) : IBookProvider
{
    public bool IsFallback => false;
    public int Priority => 1;
    public BookSource Source => BookSource.PolishNationalLibrary;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var dto = await FetchByIsbnAsync(isbn);
        if (dto != null) return dto;

        var isbn10 = IsbnConverter.ConvertIsbn13ToIsbn10(isbn);
        if (isbn10 != null)
        {
            logger.LogInformation("ISBN-13 {Isbn13} not found in PNL, retrying with ISBN-10 {Isbn10}", isbn, isbn10);
            dto = await FetchByIsbnAsync(isbn10);
        }
        
        return dto;
    }
    
    private async Task<IsbnBookDetailsDto?> FetchByIsbnAsync(string isbn)
    {
        var requestUri = $"https://data.bn.org.pl/api/networks/bibs.json?isbnIssn={isbn}";
        logger.LogInformation("Calling Polish National Library API: {RequestUri}", requestUri);

        var response = await httpClient.GetAsync(requestUri);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            logger.LogError("Polish National Library API error {StatusCote}: {ErrorContent}", response.StatusCode, errorContent);
            throw new HttpRequestException("Polish National Library API is currently unavailable or returned an error.");
        }

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("bibs", out var bibs) || bibs.GetArrayLength() == 0)
        {
            return null;
        }
        
        var dto = ParseMarcData(bibs[0]);
        if (string.IsNullOrWhiteSpace(dto.Isbn)) dto.Isbn = isbn;
        return dto;
    }

    public async Task<IEnumerable<string>> SearchIsbnsByTitleAsync(string title)
    {
        var requestUri = $"https://data.bn.org.pl/api/networks/bibs.json?title={Uri.EscapeDataString(title)}";
        logger.LogInformation("Calling Polish National Library API for title: {RequestUri}", requestUri);
    
        var response = await httpClient.GetAsync(requestUri);
        if (!response.IsSuccessStatusCode) return Enumerable.Empty<string>();
    
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
    
        if (!root.TryGetProperty("bibs", out var bibs) || bibs.GetArrayLength() == 0) 
            return Enumerable.Empty<string>();
    
        var isbns = new List<string>();

        foreach (var bib in bibs.EnumerateArray())
        {
            if (bib.TryGetProperty("marc", out var marc) && marc.TryGetProperty("fields", out var fields))
            {
                foreach (var field in fields.EnumerateArray())
                {
                    var property = field.EnumerateObject().FirstOrDefault();
                    if (property.Name == "020")
                    {
                        var isbnVal = GetSubfieldValue(property.Value, "a");
                        if (!string.IsNullOrWhiteSpace(isbnVal))
                        {
                            var cleanIsbn = isbnVal.Split(' ')[0].Replace("-", "");
                            if (!string.IsNullOrWhiteSpace(cleanIsbn))
                            {
                                isbns.Add(cleanIsbn);
                            }
                        }
                    }
                }
            }
        }
    
        return isbns.Distinct();
    }

    private IsbnBookDetailsDto? ParseMarcData(JsonElement bookData)
    {
        var dto = new IsbnBookDetailsDto
        {
            Isbn = string.Empty,
            Title = "Unknown Title",
            Authors = new List<string>(),
        };

        // Publication year is specified correctly in the main "publicationYear" field + getting it from MARC 21 is quite a hustle
        if (bookData.TryGetProperty("publicationYear", out var pubYearProp) &&
            int.TryParse(pubYearProp.GetString(), out int year))
        {
            dto.YearPublished = year;
        }

        // Processing MARC 21 (more info on MARC 21 can be found here: https://www.loc.gov/marc/bibliographic/)
        if (bookData.TryGetProperty("marc", out var marc) && marc.TryGetProperty("fields", out var fields))
        {
            foreach (var field in fields.EnumerateArray())
            {
                var property = field.EnumerateObject().FirstOrDefault();
                var tag = property.Name;
                var fieldData = property.Value;

                // 020 - ISBN
                if (tag == "020")
                {
                    var isbnVal = GetSubfieldValue(fieldData, "a");
                    if (!string.IsNullOrWhiteSpace(isbnVal))
                    {
                        dto.Isbn = isbnVal.Split(' ')[0].Replace("-", "");
                    }
                }
                // 245 - Title info
                else if (tag == "245")
                {
                    var titleMain = GetSubfieldValue(fieldData, "a");
                    var titleSubtitle = GetSubfieldValue(fieldData, "b");

                    var fullTitle = string.IsNullOrWhiteSpace(titleSubtitle)
                        ? titleMain
                        : $"{titleMain} {titleSubtitle}";

                    if (!string.IsNullOrWhiteSpace(fullTitle))
                    {
                        dto.Title = Regex.Replace(fullTitle, @"\s*[/=:]\s*$", "").Trim();
                    }
                }
                // 100 - Main author, 700 - co-authors
                else if (tag == "100" || tag == "700")
                {
                    var authorName = GetSubfieldValue(fieldData, "a");

                    if (!string.IsNullOrWhiteSpace(authorName))
                    {
                        authorName = authorName.TrimEnd(',', '.').Trim();

                        // In MARC 21 authors are provided as "surname, name"
                        var parts = authorName.Split(',');
                        if (parts.Length == 2)
                        {
                            authorName = $"{parts[1].Trim()} {parts[0].Trim()}";
                        }

                        if (!dto.Authors.Contains(authorName))
                        {
                            dto.Authors.Add(authorName);
                        }
                    }
                }
                // 260 and 264 - Publisher info (260 is the old standard, 264 is the new standard)
                else if (tag == "260" || tag == "264")
                {
                    var publisher = GetSubfieldValue(fieldData, "b");
                    if (!string.IsNullOrWhiteSpace(publisher))
                    {
                        dto.Publisher = publisher.TrimEnd(',', ';', ':').Trim();
                    }
                }
                // 041 - Language Code (subfield "a" is the language of this specific book, language of the original release would be in subfield "h")
                else if (tag == "041")
                {
                    var languageCode = GetSubfieldValue(fieldData, "a");
                    if (!string.IsNullOrWhiteSpace(languageCode))
                    {
                        dto.Language = languageCode.Trim();
                    }
                }
            }
        }
        
        return dto;
    }

    private string? GetSubfieldValue(JsonElement fieldData, string subfieldCode)
    {
        if (fieldData.ValueKind == JsonValueKind.Object && fieldData.TryGetProperty("subfields", out var subfields))
        {
            foreach (var subfieldObj in subfields.EnumerateArray())
            {
                if (subfieldObj.TryGetProperty(subfieldCode, out var value))
                {
                    return value.GetString();
                }
            }
        }
        return null;
    }
}