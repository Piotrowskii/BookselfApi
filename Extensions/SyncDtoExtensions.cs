using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Extensions;

public static class SyncDtoExtensions
{
    public static MemberBookSyncDto ToSyncDto(this MemberBook mb, IsbnBookDetailsDto? isbnBook = null)
    {
        return new MemberBookSyncDto
        {
            Id = mb.Id,
            UpdatedAt = mb.UpdatedAt,
            DeletedAt = mb.DeletedAt,
            FavouriteStatus =  mb.FavouriteStatus,
            Title = mb.Title,
            Authors = mb.Authors,
            BookStatus = mb.BookStatus,
            AddedAt = mb.AddedAt,
            NumberOfCopies = mb.NumberOfCopies,
            Isbn = mb.Isbn,
            MemberId = mb.MemberId,
            IsbnBook = isbnBook
        };
    }

    public static BookshelfSyncDto ToSyncDto(this Bookshelf bs)
    {
        return new BookshelfSyncDto
        {
            Id = bs.Id,
            UpdatedAt = bs.UpdatedAt,
            DeletedAt = bs.DeletedAt,
            Name = bs.Name,
            Order = bs.Order,
            BookWidth =  bs.BookWidth,
            MemberId = bs.MemberId
        };
    }

    public static ShelfSyncDto ToSyncDto(this Shelf s)
    {
        return new ShelfSyncDto
        {
            Id = s.Id,
            UpdatedAt = s.UpdatedAt,
            DeletedAt = s.DeletedAt,
            Order = s.Order,
            BookshelfId = s.BookshelfId
        };
    }

    public static ShelfBookSyncDto ToSyncDto(this ShelfBook sb)
    {
        return new ShelfBookSyncDto
        {
            Id = sb.Id,
            UpdatedAt = sb.UpdatedAt,
            DeletedAt = sb.DeletedAt,
            Order = sb.Order,
            MemberBookId = sb.MemberBookId,
            ShelfId = sb.ShelfId
        };
    }
}