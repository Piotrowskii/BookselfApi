using Bookself.Data;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Abstractions;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Bookself.Controllers;

[Authorize]
public class SyncController(AppDbContext context) : BaseApiController
{
    [HttpPost]
    public async Task<ActionResult<SyncResponseDto>> Sync([FromBody] SyncRequestDto request)
    {
        var currentUserId = User.GetMemberId();
        
        await ProcessMemberBooksAsync(request.Changes.MemberBooks, currentUserId);
        await ProcessBookshelvesAsync(request.Changes.Bookshelves, currentUserId);
        await ProcessShelvesAsync(request.Changes.Shelves, currentUserId);
        await ProcessShelfBooksAsync(request.Changes.ShelfBooks, currentUserId);

        await context.SaveChangesAsync();

        var updatedMemberBooks = await context.MemberBooks
            .Include(mb => mb.IsbnBook)
            .Where(mb => mb.MemberId == currentUserId && mb.RowVersion > request.LastRowVersion)
            .ToListAsync();

        var updatedBookshelves = await context.Bookshelves
            .Where(bs => bs.MemberId == currentUserId && bs.RowVersion > request.LastRowVersion)
            .ToListAsync();

        var updatedShelves = await context.Shelves
            .Where(s => s.Bookshelf.MemberId == currentUserId && s.RowVersion > request.LastRowVersion)
            .ToListAsync();

        var updatedShelfBooks = await context.ShelfBooks
            .Where(sb => sb.MemberBook.MemberId == currentUserId && sb.RowVersion > request.LastRowVersion)
            .ToListAsync();

        long newRowVersion = request.LastRowVersion;

        newRowVersion = GetMaxRowVersion(updatedMemberBooks, newRowVersion);
        newRowVersion = GetMaxRowVersion(updatedBookshelves, newRowVersion);
        newRowVersion = GetMaxRowVersion(updatedShelves, newRowVersion);
        newRowVersion = GetMaxRowVersion(updatedShelfBooks, newRowVersion);

        var response = new SyncResponseDto
        {
            NewRowVersion = newRowVersion,
            Updates = new SyncPayloadDto
            {
                MemberBooks = updatedMemberBooks.Select(x => x.ToSyncDto()).ToList(),
                Bookshelves = updatedBookshelves.Select(x => x.ToSyncDto()).ToList(),
                Shelves = updatedShelves.Select(x => x.ToSyncDto()).ToList(),
                ShelfBooks = updatedShelfBooks.Select(x => x.ToSyncDto()).ToList()
            }
        };

        return Ok(response);
    }

    private async Task ProcessMemberBooksAsync(List<MemberBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var isbn = dto.Isbn;
            if (!string.IsNullOrEmpty(isbn))
            {
                var existingIsbnBook = await context.IsbnBooks.FindAsync(isbn);
                if (existingIsbnBook == null)
                {
                    isbn = null;
                }
            }

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await context.MemberBooks.FindAsync(dto.Id);

            if (existing == null)
            {
                context.MemberBooks.Add(new MemberBook
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    IsDeleted = dto.IsDeleted,
                    IsFavourite = dto.IsFavourite,
                    Title = dto.Title,
                    Authors = dto.Authors,
                    BookStatus = dto.BookStatus,
                    AddedAt = dto.AddedAt,
                    Isbn = isbn,
                    MemberId = userId,
                    ShelfBookId = dto.ShelfBookId
                });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.IsFavourite = dto.IsFavourite;
                existing.Title = dto.Title;
                existing.Authors = dto.Authors;
                existing.BookStatus = dto.BookStatus;
                existing.AddedAt = dto.AddedAt;
                existing.Isbn = isbn;
                existing.ShelfBookId = dto.ShelfBookId;
            }
        }
    }

    private async Task ProcessBookshelvesAsync(List<BookshelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await context.Bookshelves.FindAsync(dto.Id);

            if (existing == null)
            {
                context.Bookshelves.Add(new Bookshelf 
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    IsDeleted = dto.IsDeleted,
                    Name = dto.Name,
                    MemberId = userId
                });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var bookshelf = await context.Bookshelves.FindAsync(dto.BookshelfId);
            if (bookshelf == null || bookshelf.MemberId != userId) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await context.Shelves.FindAsync(dto.Id);

            if (existing == null)
            {
                context.Shelves.Add(new Shelf 
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    IsDeleted = dto.IsDeleted,
                    Order = dto.Order,
                    BookshelfId = dto.BookshelfId
                });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                var existingBookshelf = await context.Bookshelves.FindAsync(existing.BookshelfId);
                if (existingBookshelf == null || existingBookshelf.MemberId != userId) continue;

                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.Order = dto.Order;
                existing.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var shelf = await context.Shelves.Include(s => s.Bookshelf).FirstOrDefaultAsync(s => s.Id == dto.ShelfId);
            if (shelf == null || shelf.Bookshelf.MemberId != userId) continue;

            var memberBook = await context.MemberBooks.FindAsync(dto.MemberBookId);
            if (memberBook == null || memberBook.MemberId != userId) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await context.ShelfBooks.FindAsync(dto.Id);

            if (existing == null)
            {
                context.ShelfBooks.Add(new ShelfBook
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    IsDeleted = dto.IsDeleted,
                    Order = dto.Order,
                    MemberBookId = dto.MemberBookId,
                    ShelfId = dto.ShelfId
                });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.Order = dto.Order;
                existing.MemberBookId = dto.MemberBookId;
                existing.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}