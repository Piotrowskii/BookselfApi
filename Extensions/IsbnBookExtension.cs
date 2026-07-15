using Bookself.DTOs;
using Bookself.Entities;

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
            CoverUrl = book.CoverUrl,
            Authors = book.Authors
        };
    }
}