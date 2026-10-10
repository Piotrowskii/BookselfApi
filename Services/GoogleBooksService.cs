using System.Text.Json;
using Bookself.DTOs;
using Bookself.Entities.Enums;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class GoogleBooksService : IBookProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<GoogleBooksService> _logger;

    public bool IsFallback => true;
    public int Priority => 99;
    public BookSource Source => BookSource.GoogleBooks;

    public GoogleBooksService(HttpClient httpClient, IConfiguration config, ILogger<GoogleBooksService> logger)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri("https://www.googleapis.com/books/v1/");
        _apiKey = config["GoogleBooksApiKey"] ?? throw new InvalidOperationException("Missing 'GoogleBooksApiKey' in configuration.");
        _logger = logger;
    }

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        _logger.LogWarning("[FALLBACK TRIGGERED] Google Books API used to search for ISBN: {Isbn}", isbn);
        
        var requestUri = $"volumes?q=isbn:{isbn}&key={_apiKey}";
        _logger.LogDebug("Calling Google Books API: {BaseAddress}{RequestUri}", _httpClient.BaseAddress, requestUri);

        var response = await _httpClient.GetAsync($"volumes?q=isbn:{isbn}&key={_apiKey}");

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            _logger.LogError("Google Books API error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
            throw new HttpRequestException("Google Books API is currently unavailable or returned an error.");
        }

        var content = await response.Content.ReadAsStringAsync();
        var googleResponse = JsonSerializer.Deserialize<GoogleBooksResponse>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        var bookData = googleResponse?.Items?.FirstOrDefault()?.VolumeInfo;

        if (bookData == null) return null;

        return new IsbnBookDetailsDto
        {
            Isbn = isbn,
            Title = bookData.Title ?? "Unknown Title",
            Description = bookData.Description,
            Publisher = bookData.Publisher,
            YearPublished = ParsePublishedDateYear(bookData.PublishedDate),
            Language = bookData.Language,
            CoverUrl = bookData.ImageLinks?.Thumbnail,
            Authors = bookData.Authors ?? [],
        };
    }
    private int? ParsePublishedDateYear(string? publishedDate)
    {
        if (string.IsNullOrWhiteSpace(publishedDate) || publishedDate.Length < 4) return null;

        if (int.TryParse(publishedDate.AsSpan(0, 4), out int year)) return year;

        return null;
    }
}

public class GoogleBooksResponse
{
    public List<GoogleBookItem>? Items { get; set; }
}

public class GoogleBookItem
{
    public VolumeInfo? VolumeInfo { get; set; }
}

public class VolumeInfo
{
    public string? Title { get; set; }
    public string ? Description { get; set; }
    public string? Publisher { get; set; }
    public string? PublishedDate { get; set; }
    public string? Language { get; set; }
    public List<string>? Authors { get; set; }
    public ImageLinks? ImageLinks { get; set; }
}

public class ImageLinks
{
    public string? Thumbnail { get; set; }
}