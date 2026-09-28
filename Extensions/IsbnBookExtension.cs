using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Extensions;

public static class IsbnBookExtension
{
    public static IsbnBookDetailsDto ToDto(this IsbnBook book)
    {
        return new IsbnBookDetailsDto
        {
            Isbn = book.Isbn,
            Title = book.Title,
            Description = book.Description,
            Publisher = book.Publisher,
            YearPublished = book.YearPublished,
            Language = book.Language,
            CoverUrl = book.GetBestCoverUrl(),
            Authors = book.Authors
        };
    }

    public static BookSourceLanguage GetLanguageGroup(this IsbnBook book)
    {
        return book.Sources.Count > 0
            ? book.Sources[0].GetLanguage()
            : BookSource.Unknown.GetLanguage();
    }

    public static string? GetBestCoverUrl(this IsbnBook book)
    {
        if (book.Covers == null || book.Covers.Count == 0) return null;
        
        return book.Covers
            .OrderBy(c => c.Source == BookSource.GoogleBooks ? 1 : 0)
            .Select(c => c.Url)
            .FirstOrDefault();
    }
}