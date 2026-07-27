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

namespace Bookself.Controllers;

[Authorize]
public class SyncController(IUnitOfWork unitOfWork) : BaseApiController
{
    [HttpPost]
    public async Task<ActionResult<SyncResponseDto>> Sync([FromBody] SyncRequestDto request)
    {
        var currentUserId = User.GetMemberId();
        
        await ProcessMemberBooksAsync(request.Changes.MemberBooks, currentUserId);
        await ProcessBookshelvesAsync(request.Changes.Bookshelves, currentUserId);
        await ProcessShelvesAsync(request.Changes.Shelves, currentUserId);
        await ProcessShelfBooksAsync(request.Changes.ShelfBooks, currentUserId);

        await unitOfWork.Complete();

        var updatedMemberBooks = await unitOfWork.MemberBookRepository.GetUpdatedMemberBooksAsync(currentUserId, request.LastRowVersion);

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

        var existingBooks = await unitOfWork.MemberBookRepository.GetExistingMemberBooksAsync(ids, userId);

        var isnbs = incoming
            .Where(d => !string.IsNullOrEmpty(d.Isbn))
            .Select(d => d.Isbn!)
            .Distinct()
            .ToList();

        var validIsbns = await unitOfWork.MemberBookRepository.GetValidIsbnsAsync(isnbs);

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