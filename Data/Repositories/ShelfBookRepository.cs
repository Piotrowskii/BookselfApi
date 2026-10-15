using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class ShelfBookRepository(AppDbContext context) : IShelfBookRepository
{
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
    
    public async Task<bool> HasUpdatesAsync(string userId, long lastRowVersion)
    {
        return await context.ShelfBooks
            .AnyAsync(sb => sb.MemberBook.MemberId == userId && sb.RowVersion > lastRowVersion);
    }
    
    public async Task DeleteAllByUserAsync(string userId)
    {
        await context.ShelfBooks
            .Where(sb => sb.MemberBook.MemberId == userId)
            .ExecuteDeleteAsync();
    }
}