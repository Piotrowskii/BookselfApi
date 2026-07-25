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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}using Bookself.Data;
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = (await context.IsbnBooks
            .Where(b => isnbs.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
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

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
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
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.IsDeleted = dto.IsDeleted;
                bookshelf.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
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
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.IsDeleted = dto.IsDeleted;
                shelf.Order = dto.Order;
                shelf.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var shelfIds = incoming.Select(d => d.ShelfId)
            .Distinct()
            .ToList();

        var ownedShelfIds = (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

        var memberBooksIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = (await context.MemberBooks
            .Where(mb => memberBooksIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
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
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.IsDeleted = dto.IsDeleted;
                shelfBook.Order = dto.Order;
                shelfBook.MemberBookId = dto.MemberBookId;
                shelfBook.ShelfId = dto.ShelfId;
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}
            }
        }
    }
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntity
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}