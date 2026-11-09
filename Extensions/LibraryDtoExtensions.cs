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

    public static SyncPayloadDto ToSyncPayload(
        this Bookshelf bookshelf,
        IReadOnlyDictionary<string, IsbnBookDetailsDto> books)
    {
        var shelves = bookshelf.Shelves
            .OrderBy(s => s.Order)
            .ToList();
        
        var shelfBooks = shelves
            .SelectMany(s => s.Books)
            .Where(sb => sb.MemberBook != null)
            .OrderBy(sb => sb.Order)
            .ToList();
        
        var memberBooks = shelfBooks
            .Select(sb => sb.MemberBook)
            .DistinctBy(mb => mb.Id)
            .ToList();

        return new SyncPayloadDto()
        {
            Bookshelves = [bookshelf.ToSyncDto()],
            Shelves = shelves.Select(s => s.ToSyncDto()).ToList(),
            ShelfBooks = shelfBooks.Select(sb => sb.ToSyncDto()).ToList(),
            MemberBooks = memberBooks
                .Select(mb => mb.ToSyncDto(
                    mb.Isbn != null && books.TryGetValue(mb.Isbn, out var b) ? b : null))
                .ToList()
        };
    }
}