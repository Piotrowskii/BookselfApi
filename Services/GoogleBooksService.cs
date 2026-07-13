using System.Text.Json;
using Bookself.DTOs;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class GoogleBooksService : IBookProvider
{
    private readonly HttpClient _httpClient;

    public GoogleBooksService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<BookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var response = await _httpClient.GetAsync($"volumes?q=isbn:{isbn}");

        if (!response.IsSuccessStatusCode) return null;

        var content = await response.Content.ReadAsStringAsync();
        var googleResponse = JsonSerializer.Deserialize<GoogleBooksResponse>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        var bookData = googleResponse?.Items?.FirstOrDefault()?.VolumeInfo;

        if (bookData == null) return null;

        return new BookDetailsDto
        {
            Isbn = isbn,
            Title = bookData.Title ?? "Unknown Title",
            Description = bookData.Description,
            Publisher = bookData.Publisher,
            YearPublished = bookData.PublishedDate,
            Country = bookData.Country,
            CoverUrl = bookData.ImageLinks?.Thumbnail,
            Authors = bookData.Authors ?? [],
        };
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
    public int? PublishedDate { get; set; }
    public string? Country { get; set; }
    public List<string>? Authors { get; set; }
    public ImageLinks? ImageLinks { get; set; }
}

public class ImageLinks
{
    public string? Thumbnail { get; set; }
}