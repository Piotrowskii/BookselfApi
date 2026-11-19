using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Bookself.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class BookshelfRepository(AppDbContext context) : IBookshelfRepository
{
    public async Task<Dictionary<Guid, Bookshelf>> GetExistingBookshelvesAsync(List<Guid> ids, string userId)
    {
        return await context.Bookshelves
            .Where(bs => ids.Contains(bs.Id) && bs.MemberId == userId)
            .ToDictionaryAsync(bs => bs.Id);
    }

    public void AddBookshelf(Bookshelf bookshelf)
    {
        context.Bookshelves.Add(bookshelf);
    }

    public async Task<List<Bookshelf>> GetUpdatedBookshelvesAsync(string userId, long lastRowVersion)
    {
        return await context.Bookshelves
            .Where(bs => bs.MemberId == userId && bs.RowVersion > lastRowVersion)
            .ToListAsync();
    }

    public async Task<HashSet<Guid>> GetOwnedBookshelfIdsAsync(List<Guid> bookshelfIds, string userId)
    {
        return (await context.Bookshelves
            .Where(bs => bookshelfIds.Contains(bs.Id) && bs.MemberId == userId)
            .Select(bs => bs.Id)
            .ToListAsync())
            .ToHashSet();
    }

    public async Task<List<Bookshelf>> GetFullLibraryAsync(string memberId)
    {
        return await context.Bookshelves
            .Where(bs => bs.MemberId == memberId && bs.DeletedAt == null)
            .Include(bs => bs.Shelves.Where(s =>s.DeletedAt == null))
                .ThenInclude(s => s.Books.Where(sb => sb.DeletedAt == null && sb.MemberBook.DeletedAt == null))
                .ThenInclude(sb => sb.MemberBook)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<List<BookshelfNameDto>> GetBookshelfNamesAsync(string memberId)
    {
        return await context.Bookshelves
            .Where(bs => bs.MemberId == memberId && bs.DeletedAt == null)
            .OrderBy(bs => bs.Name)
            .Select(bs => new BookshelfNameDto
            {
                Id = bs.Id,
                Name = bs.Name,
                Order = bs.Order
            })
            .ToListAsync();
    }

    public async Task<Bookshelf?> GetBookshelfByIdAsync(Guid id, string memberId)
    {
        return await context.Bookshelves
            .Where(bs => bs.Id == id && bs.MemberId == memberId && bs.DeletedAt == null)
            .Include(bs => bs.Shelves.Where(s =>s.DeletedAt == null))
                .ThenInclude(s => s.Books.Where(sb => sb.DeletedAt == null && sb.MemberBook.DeletedAt == null))
                .ThenInclude(sb => sb.MemberBook)
            .AsSplitQuery()
            .FirstOrDefaultAsync();
    }
    
    public async Task<bool> HasUpdatesAsync(string userId, long lastRowVersion)
    {
        return await context.Bookshelves
            .AnyAsync(bs => bs.MemberId == userId && bs.RowVersion > lastRowVersion);
    }
    
    public async Task DeleteAllByUserAsync(string userId)
    {
        await context.Bookshelves
            .Where(bs => bs.MemberId == userId)
            .ExecuteDeleteAsync();
    }
}