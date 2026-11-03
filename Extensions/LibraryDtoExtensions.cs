using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Extensions;

public static class LibraryDtoExtensions
{
    public static IEnumerable<string> GetIsbns(this IEnumerable<Bookshelf> bookshelves) => bookshelves
        .SelectMany(bs => bs.Shelves)
        .SelectMany(s => s.Books)
        .Select(sb => sb.MemberBook?.Isbn)
        .Where(i => !string.IsNullOrEmpty(i))
        .Select(i => i!)
        .Distinct();
    
    public static LibraryBookshelfDto ToLibraryDto(this Bookshelf bookshelf, IReadOnlyDictionary<string, IsbnBookDetailsDto> books)
    {
        return new LibraryBookshelfDto
        {
            Id = bookshelf.Id,
            Name = bookshelf.Name,
            Order = bookshelf.Order,
            BookWidth =  bookshelf.BookWidth,
            Shelves = bookshelf.Shelves
                .OrderBy(s => s.Order)
                .Select(s => s.ToLibraryDto(books))
                .ToList()
        };
    }

    public static LibraryShelfDto ToLibraryDto(this Shelf shelf, IReadOnlyDictionary<string, IsbnBookDetailsDto> books)
    {
        return new LibraryShelfDto
        {
            Id = shelf.Id,
            Order = shelf.Order,
            Books = shelf.Books
                .Where(sb => sb.MemberBook != null)
                .OrderBy(sb => sb.Order)
                .Select(sb => sb.MemberBook!.ToLibraryDto(sb.Order, books))
                .ToList()
        };
    }

    public static LibraryBookDto ToLibraryDto(this MemberBook memberBook, int order, IReadOnlyDictionary<string, IsbnBookDetailsDto> books)
    {
        return new LibraryBookDto
        {
            Id = memberBook.Id,
            Order = order,
            Title = memberBook.Title,
            Authors = memberBook.Authors,
            BookStatus = memberBook.BookStatus,
            NumberOfCopies = memberBook.NumberOfCopies,
            Isbn = memberBook.Isbn,
            CoverUrl = memberBook.Isbn != null && books.TryGetValue(memberBook.Isbn, out var b) ? b.CoverUrl : null,
        };
    }
}