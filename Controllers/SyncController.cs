using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Abstractions;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Bookself.Services.Interfaces;

namespace Bookself.Controllers;

[Authorize]
public class SyncController(IUnitOfWork unitOfWork, IBookService bookService, IAchievementService achievementService) : BaseApiController
{
    [HttpPost]
    public async Task<ActionResult<SyncResponseDto>> Sync([FromBody] SyncRequestDto request)
    {
        var currentUserId = User.GetMemberId();
        
        await ProcessMemberBooksAsync(request.Changes.MemberBooks, currentUserId);
        await ProcessBookshelvesAsync(request.Changes.Bookshelves, currentUserId);
        await unitOfWork.Complete();
        await ProcessShelvesAsync(request.Changes.Shelves, currentUserId);
        await unitOfWork.Complete();
        await ProcessShelfBooksAsync(request.Changes.ShelfBooks, currentUserId);
        await unitOfWork.Complete();

        await achievementService.EvaluateAsync(currentUserId);

        var updatedMemberBooks = await unitOfWork.MemberBookRepository.GetUpdatedMemberBooksAsync(currentUserId, request.LastRowVersion);

        var isbns = updatedMemberBooks
            .Where(mb => !string.IsNullOrEmpty(mb.Isbn))
            .Select(mb => mb.Isbn!)
            .Distinct();

        var books = await bookService.GetMergedBooksByIsbnAsync(isbns, request.PreferredLanguage);

        var updatedBookshelves = await unitOfWork.BookshelfRepository.GetUpdatedBookshelvesAsync(currentUserId, request.LastRowVersion);

        var updatedShelves = await unitOfWork.ShelfRepository.GetUpdatedShelvesAsync(currentUserId, request.LastRowVersion);

        var updatedShelfBooks = await unitOfWork.ShelfBookRepository.GetUpdatedShelfBooksAsync(currentUserId, request.LastRowVersion);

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
                MemberBooks = updatedMemberBooks.Select(x => x.ToSyncDto(x.Isbn != null && books.TryGetValue(x.Isbn, out var b) ? b : null)).ToList(),
                Bookshelves = updatedBookshelves.Select(x => x.ToSyncDto()).ToList(),
                Shelves = updatedShelves.Select(x => x.ToSyncDto()).ToList(),
                ShelfBooks = updatedShelfBooks.Select(x => x.ToSyncDto()).ToList()
            }
        };

        return Ok(response);
    }

    [HttpGet("check")]
    public async Task<ActionResult<SyncCheckResponseDto>> CheckForUpdates([FromQuery] long lastRowVersion)
    {
        var userId = User.GetMemberId();
        
        var hasUpdates =
            await unitOfWork.MemberBookRepository.HasUpdatesAsync(userId, lastRowVersion) ||
            await unitOfWork.BookshelfRepository.HasUpdatesAsync(userId, lastRowVersion) ||
            await unitOfWork.ShelfRepository.HasUpdatesAsync(userId, lastRowVersion) ||
            await unitOfWork.ShelfBookRepository.HasUpdatesAsync(userId, lastRowVersion);

        return Ok(new SyncCheckResponseDto { HasUpdates = hasUpdates });
    }

    [HttpDelete]
    public async Task<ActionResult> DeleteAllSyncedData()
    {
        var userId = User.GetMemberId();
        await using var transaction = await unitOfWork.BeginTransactionAsync();
        
        await unitOfWork.ShelfBookRepository.DeleteAllByUserAsync(userId);
        await unitOfWork.ShelfRepository.DeleteAllByUserAsync(userId);
        await unitOfWork.BookshelfRepository.DeleteAllByUserAsync(userId);
        await unitOfWork.MemberBookRepository.DeleteAllByUserAsync(userId);
        
        await transaction.CommitAsync();

        return NoContent();
    }

    private async Task ProcessMemberBooksAsync(List<MemberBookSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBooks = await unitOfWork.MemberBookRepository.GetExistingMemberBooksAsync(ids, userId);

        var isbns = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = await unitOfWork.MemberBookRepository.GetValidIsbnsAsync(isbns);

        foreach (var dto in incoming)
        {
            var isbn = !string.IsNullOrEmpty(dto.Isbn) && validIsbns.Contains(dto.Isbn) ? dto.Isbn : null;
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBooks.TryGetValue(dto.Id, out var existing))
            {
                unitOfWork.MemberBookRepository.AddMemberBook(new MemberBook
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    DeletedAt = dto.DeletedAt,
                    FavouriteStatus = dto.FavouriteStatus,
                    Title = dto.Title,
                    Authors = dto.Authors,
                    BookStatus = dto.BookStatus,
                    AddedAt = dto.AddedAt,
                    NumberOfCopies = Math.Max(1, dto.NumberOfCopies),
                    Isbn = isbn,
                    MemberId = userId,
                });
            }
            else if (dateToSet > existing.UpdatedAt)
            {
                existing.UpdatedAt = dateToSet;
                existing.DeletedAt = dto.DeletedAt;
                existing.FavouriteStatus = dto.FavouriteStatus;
                existing.Title = dto.Title;
                existing.Authors = dto.Authors;
                existing.BookStatus = dto.BookStatus;
                existing.AddedAt = dto.AddedAt;
                existing.NumberOfCopies = Math.Max(1, dto.NumberOfCopies);
                existing.Isbn = isbn;
            }
        }
    }

    private async Task ProcessBookshelvesAsync(List<BookshelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var ids = incoming.Select(d => d.Id).ToList();

        var existingBookshelves = await unitOfWork.BookshelfRepository.GetExistingBookshelvesAsync(ids, userId);

        foreach (var dto in incoming)
        {
            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingBookshelves.TryGetValue(dto.Id, out var bookshelf))
            {
                unitOfWork.BookshelfRepository.AddBookshelf(new Bookshelf 
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    DeletedAt = dto.DeletedAt,
                    Name = dto.Name,
                    Order = dto.Order,
                    BookWidth = dto.BookWidth,
                    MemberId = userId
                });
            }
            else if (dateToSet > bookshelf.UpdatedAt)
            {
                bookshelf.UpdatedAt = dateToSet;
                bookshelf.DeletedAt = dto.DeletedAt;
                bookshelf.Name = dto.Name;
                bookshelf.Order = dto.Order;
                bookshelf.BookWidth = dto.BookWidth;
            }
        }
    }

    private async Task ProcessShelvesAsync(List<ShelfSyncDto> incoming, string userId)
    {
        if (incoming == null || incoming.Count == 0) return;

        var bookshelfIds = incoming.Select(d => d.BookshelfId)
            .Distinct()
            .ToList();

        var ownedBookshelfIds = await unitOfWork.BookshelfRepository.GetOwnedBookshelfIdsAsync(bookshelfIds, userId);

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelves = await unitOfWork.ShelfRepository.GetExistingShelvesAsync(ids, userId);

        foreach (var dto in incoming)
        {
            if (!ownedBookshelfIds.Contains(dto.BookshelfId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelves.TryGetValue(dto.Id, out var shelf))
            {
                unitOfWork.ShelfRepository.AddShelf(new Shelf 
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    DeletedAt = dto.DeletedAt,
                    Order = dto.Order,
                    BookshelfId = dto.BookshelfId
                });
            }
            else if (dateToSet > shelf.UpdatedAt)
            {
                shelf.UpdatedAt = dateToSet;
                shelf.DeletedAt = dto.DeletedAt;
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

        var ownedShelfIds = await unitOfWork.ShelfRepository.GetOwnedShelfIdsAsync(shelfIds, userId);

        var memberBookIds = incoming.Select(d => d.MemberBookId)
            .Distinct()
            .ToList();

        var ownedMemberBooksIds = await unitOfWork.MemberBookRepository.GetOwnedMemberBookIdsAsync(memberBookIds, userId);

        var ids = incoming.Select(d => d.Id).ToList();

        var existingShelfBooks = await unitOfWork.ShelfBookRepository.GetExistingShelfBooksAsync(ids, userId);

        foreach (var dto in incoming)
        {
            if (!ownedShelfIds.Contains(dto.ShelfId) || !ownedMemberBooksIds.Contains(dto.MemberBookId)) continue;

            var dateToSet = dto.UpdatedAt > DateTime.UtcNow ? DateTime.UtcNow : dto.UpdatedAt;

            if (!existingShelfBooks.TryGetValue(dto.Id, out var shelfBook))
            {
                unitOfWork.ShelfBookRepository.AddShelfBook(new ShelfBook
                {
                    Id = dto.Id,
                    UpdatedAt = dateToSet,
                    DeletedAt = dto.DeletedAt,
                    Order = dto.Order,
                    MemberBookId = dto.MemberBookId,
                    ShelfId = dto.ShelfId
                });
            }
            else if (dateToSet > shelfBook.UpdatedAt)
            {
                shelfBook.UpdatedAt = dateToSet;
                shelfBook.DeletedAt = dto.DeletedAt;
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