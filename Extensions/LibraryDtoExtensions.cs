using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Extensions;

public static class LibraryDtoExtensions
{
    public static LibraryBookshelfDto ToLibraryDto(this Bookshelf bookshelf)
    {
        return new LibraryBookshelfDto()
        {
            Id = bookshelf.Id,
            Name = bookshelf.Name,
            Order = bookshelf.Order,
            BookWidth =  bookshelf.BookWidth,
            Shelves = bookshelf.Shelves
                .OrderBy(s => s.Order)
                .Select(s => s.ToLibraryDto())
                .ToList()
        };
    }

    public static LibraryShelfDto ToLibraryDto(this Shelf shelf)
    {
        return new LibraryShelfDto
        {
            Id = shelf.Id,
            Order = shelf.Order,
            Books = shelf.Books
                .Where(sb => sb.MemberBook != null)
                .OrderBy(sb => sb.Order)
                .Select(sb => sb.MemberBook!.ToLibraryDto(sb.Order))
                .ToList()
        };
    }

    public static LibraryBookDto ToLibraryDto(this MemberBook memberBook, int order)
    {
        return new LibraryBookDto
        {
            Id = memberBook.Id,
            Order = order,
            Title = memberBook.Title,
            Authors = memberBook.Authors,
            BookStatus = memberBook.BookStatus,
            Isbn = memberBook.Isbn,
            CoverUrl = memberBook.IsbnBook?.GetBestCoverUrl(),
        };
    }
}