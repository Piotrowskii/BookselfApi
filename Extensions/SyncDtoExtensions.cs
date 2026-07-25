using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Extensions;

public static class SyncDtoExtensions
{
    public static MemberBookSyncDto ToSyncDto(this MemberBook mb)
    {
        return new MemberBookSyncDto
        {
            Id = mb.Id,
            UpdatedAt = mb.UpdatedAt,
            IsDeleted = mb.IsDeleted,
            IsFavourite = mb.IsFavourite,
            Title = mb.Title,
            Authors = mb.Authors,
            BookStatus = mb.BookStatus,
            AddedAt = mb.AddedAt,
            Isbn = mb.Isbn,
            MemberId = mb.MemberId,
            ShelfBookId = mb.ShelfBookId,
            IsbnBook = mb.IsbnBook?.ToDto()
        };
    }

    public static BookshelfSyncDto ToSyncDto(this Bookshelf bs)
    {
        return new BookshelfSyncDto
        {
            Id = bs.Id,
            UpdatedAt = bs.UpdatedAt,
            IsDeleted = bs.IsDeleted,
            Name = bs.Name,
            MemberId = bs.MemberId
        };
    }

    public static ShelfSyncDto ToSyncDto(this Shelf s)
    {
        return new ShelfSyncDto
        {
            Id = s.Id,
            UpdatedAt = s.UpdatedAt,
            IsDeleted = s.IsDeleted,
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
            IsDeleted = sb.IsDeleted,
            Order = sb.Order,
            MemberBookId = sb.MemberBookId,
            ShelfId = sb.ShelfId
        };
    }
}