using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class SyncRepository(AppDbContext context) : ISyncRepository
{
    public async Task<Dictionary<Guid, MemberBook>> GetExistingMemberBooksAsync(List<Guid> ids, string userId)
    {
        return await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);
    }

    public async Task<HashSet<string>> GetValidIsbnsAsync(List<string> isbns)
    {
        return (await context.IsbnBooks
            .Where(b => isbns.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();
    }

    public void AddMemberBook(MemberBook memberBook)
    {
        context.MemberBooks.Add(memberBook);
    }

    public async Task<List<MemberBook>> GetUpdatedMemberBooksAsync(string userId, long lastRowVersion)
    {
        return await context.MemberBooks
            .Include(mb => mb.IsbnBook)
            .Where(mb => mb.MemberId == userId && mb.RowVersion > lastRowVersion)
            .ToListAsync();
    }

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

    public async Task<Dictionary<Guid, Shelf>> GetExistingShelvesAsync(List<Guid> ids, string userId)
    {
        return await context.Shelves
            .Where(s => ids.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .ToDictionaryAsync(s => s.Id);
    }

    public void AddShelf(Shelf shelf)
    {
        context.Shelves.Add(shelf);
    }

    public async Task<List<Shelf>> GetUpdatedShelvesAsync(string userId, long lastRowVersion)
    {
        return await context.Shelves
            .Where(s => s.Bookshelf.MemberId == userId && s.RowVersion > lastRowVersion)
            .ToListAsync();
    }

    public async Task<HashSet<Guid>> GetOwnedShelfIdsAsync(List<Guid> shelfIds, string userId)
    {
        return (await context.Shelves
            .Where(s => shelfIds.Contains(s.Id) && s.Bookshelf.MemberId == userId)
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();
    }

    public async Task<HashSet<Guid>> GetOwnedMemberBookIdsAsync(List<Guid> memberBookIds, string userId)
    {
        return (await context.MemberBooks
            .Where(mb => memberBookIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();
    }
    
    public async Task<Dictionary<Guid, ShelfBook>> GetExistingShelfBooksAsync(List<Guid> ids, string userId)
    {
        return await context.ShelfBooks
            .Where(sb => ids.Contains(sb.Id) && sb.MemberBook.MemberId == userId)
            .ToDictionaryAsync(sb => sb.Id);
    }

    public void AddShelfBook(ShelfBook shelfBook)
    {
        context.ShelfBooks.Add(shelfBook);
    }

    public async Task<List<ShelfBook>> GetUpdatedShelfBooksAsync(string userId, long lastRowVersion)
    {
        return await context.ShelfBooks
            .Where(sb => sb.MemberBook.MemberId == userId && sb.RowVersion > lastRowVersion)
            .ToListAsync();
    }
}