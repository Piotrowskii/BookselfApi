using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Extensions;

public static class IsbnBookExtension
{
    public static IsbnBookDetailsDto ToDto(this IsbnBook book) => new()
    {
        Isbn = book.Isbn,
        Title = book.Title,
        Description = book.Description,
        Publisher = book.Publisher,
        YearPublished = book.YearPublished,
        Language = book.Language,
        CoverUrl = book.CoverUrl,
        Authors = book.Authors,
        BookSources = [book.Source],
        UpdatedAt = book.UpdatedAt
    };

    public static BookSourceLanguage GetLanguageGroup(this IsbnBook book) => book.Source.GetLanguage();
}