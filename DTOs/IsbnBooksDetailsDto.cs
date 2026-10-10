using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class IsbnBookDetailsDto
{
    public required string Isbn {get; set;}
    public required string Title {get; set;}
    public string? Description {get; set;}
    public string? Publisher {get; set;}
    public int? YearPublished {get; set;}
    public string? Language {get; set;}
    public string? CoverUrl { get; set; }
    public List<String> Authors {get; set;} = [];
    public List<BookSource> BookSources { get; set;} = [];
    public DateTime UpdatedAt { get; set; }
}