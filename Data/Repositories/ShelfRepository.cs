using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class ShelfRepository(AppDbContext context) : IShelfRepository
{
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
    
    public async Task<bool> HasUpdatesAsync(string userId, long lastRowVersion)
    {
        return await context.Shelves
            .AnyAsync(s => s.Bookshelf.MemberId == userId && s.RowVersion > lastRowVersion);
    }

    public async Task DeleteAllByUserAsync(string userId)
    {
        await context.Shelves
            .Where(s => s.Bookshelf.MemberId == userId)
            .ExecuteDeleteAsync();
    }
}