using Bookself.Data;
using Bookself.DTOs;
using Bookself.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Bookself.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly AppDbContext _context;

    public SyncController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<ActionResult<SyncResponseDto>> Sync([FromBody] SyncRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        
        await ProcessMemberBooksAsync(request.Changes.MemberBooks, userId);
        await ProcessBookshelvesAsync(request.Changes.Bookshelves, userId);
        await ProcessShelvesAsync(request.Changes.Shelves);
        await ProcessShelfBooksAsync(request.Changes.ShelfBooks);

        await _context.SaveChangesAsync();

        var updatedMemberBooks = await _context.MemberBooks
            .Include(mb => mb.IsbnBook)
            .Where(mb => mb.MemberId == userId && mb.RowVersion > request.LastRowVersion)
            .Select(mb => new MemberBookSyncDto
            {
                Id = mb.Id, UpdatedAt = mb.UpdatedAt, IsDeleted = mb.IsDeleted, RowVersion = mb.RowVersion,
                IsFavourite = mb.IsFavourite, Title = mb.Title, Authors = mb.Authors, BookStatus = mb.BookStatus,
                AddedAt = mb.AddedAt, Isbn = mb.Isbn, MemberId = mb.MemberId, ShelfBookId = mb.ShelfBookId,
                // Używamy Twojego istniejącego DTO:
                IsbnBook = mb.IsbnBook != null ? new IsbnBookDetailsDto 
                {
                    Isbn = mb.IsbnBook.Isbn,
                    Title = mb.IsbnBook.Title,
                    Description = mb.IsbnBook.Description,
                    Publisher = mb.IsbnBook.Publisher,
                    YearPublished = mb.IsbnBook.YearPublished,
                    Language = mb.IsbnBook.Language,
                    CoverUrl = mb.IsbnBook.CoverUrl,
                    Authors = mb.IsbnBook.Authors
                } : null
            }).ToListAsync();

        var updatedBookshelves = await _context.Bookshelves
            .Where(bs => bs.MemberId == userId && bs.RowVersion > request.LastRowVersion)
            .Select(bs => new BookshelfSyncDto
            {
                Id = bs.Id, UpdatedAt = bs.UpdatedAt, IsDeleted = bs.IsDeleted, RowVersion = bs.RowVersion,
                Name = bs.Name, MemberId = bs.MemberId
            }).ToListAsync();

        var updatedShelves = await _context.Shelves
            .Where(s => s.Bookshelf.MemberId == userId && s.RowVersion > request.LastRowVersion)
            .Select(s => new ShelfSyncDto
            {
                Id = s.Id, UpdatedAt = s.UpdatedAt, IsDeleted = s.IsDeleted, RowVersion = s.RowVersion,
                Order = s.Order, BookshelfId = s.BookshelfId
            }).ToListAsync();

        var updatedShelfBooks = await _context.ShelfBooks
            .Where(sb => sb.MemberBook.MemberId == userId && sb.RowVersion > request.LastRowVersion)
            .Select(sb => new ShelfBookSyncDto
            {
                Id = sb.Id, UpdatedAt = sb.UpdatedAt, IsDeleted = sb.IsDeleted, RowVersion = sb.RowVersion,
                Order = sb.Order, MemberBookId = sb.MemberBookId, ShelfId = sb.ShelfId
            }).ToListAsync();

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
                MemberBooks = updatedMemberBooks,
                Bookshelves = updatedBookshelves,
                Shelves = updatedShelves,
                ShelfBooks = updatedShelfBooks
            }
        };

        return Ok(response);
    }

    private async Task ProcessMemberBooksAsync(List<MemberBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            if (!string.IsNullOrEmpty(dto.Isbn) && dto.IsbnBook != null)
            {
                var existingIsbnBook = await _context.IsbnBooks.FindAsync(dto.Isbn);
                if (existingIsbnBook == null)
                {
                    _context.IsbnBooks.Add(new IsbnBook
                    {
                        Isbn = dto.IsbnBook.Isbn,
                        Title = dto.IsbnBook.Title,
                        Description = dto.IsbnBook.Description,
                        Publisher = dto.IsbnBook.Publisher,
                        YearPublished = dto.IsbnBook.YearPublished,
                        Language = dto.IsbnBook.Language,
                        CoverUrl = dto.IsbnBook.CoverUrl,
                        Authors = dto.IsbnBook.Authors
                    });
                }
            }

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await _context.MemberBooks.FindAsync(dto.Id);

            if (existing == null)
            {
                _context.MemberBooks.Add(new MemberBook
                {
                    Id = dto.Id, UpdatedAt = dateToSet, IsDeleted = dto.IsDeleted,
                    IsFavourite = dto.IsFavourite, Title = dto.Title, Authors = dto.Authors,
                    BookStatus = dto.BookStatus, AddedAt = dto.AddedAt, 
                    Isbn = dto.Isbn,
                    MemberId = userId, ShelfBookId = dto.ShelfBookId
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
                existing.Isbn = dto.Isbn;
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
            var existing = await _context.Bookshelves.FindAsync(dto.Id);

            if (existing == null)
            {
                _context.Bookshelves.Add(new Bookshelf { Id = dto.Id, UpdatedAt = dateToSet, IsDeleted = dto.IsDeleted, Name = dto.Name, MemberId = userId });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.Name = dto.Name;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await _context.Shelves.FindAsync(dto.Id);

            if (existing == null)
            {
                _context.Shelves.Add(new Shelf { Id = dto.Id, UpdatedAt = dateToSet, IsDeleted = dto.IsDeleted, Order = dto.Order, BookshelfId = dto.BookshelfId });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.IsDeleted = dto.IsDeleted;
                existing.Order = dto.Order;
                existing.BookshelfId = dto.BookshelfId;
            }
        }
    }

    private async Task ProcessShelfBooksAsync(List<ShelfBookSyncDto> incoming)
    {
        if (incoming == null || incoming.Count == 0) return;
        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;
            var existing = await _context.ShelfBooks.FindAsync(dto.Id);

            if (existing == null)
            {
                _context.ShelfBooks.Add(new ShelfBook { Id = dto.Id, UpdatedAt = dateToSet, IsDeleted = dto.IsDeleted, Order = dto.Order, MemberBookId = dto.MemberBookId, ShelfId = dto.ShelfId });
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
    
    private long GetMaxRowVersion<T>(List<T> entities, long currentMax) where T : SyncEntityDto
    {
        if (entities == null || entities.Count == 0) return currentMax;
        return Math.Max(currentMax, entities.Max(e => e.RowVersion));
    }
}