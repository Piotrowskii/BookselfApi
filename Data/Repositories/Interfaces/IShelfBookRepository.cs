using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IShelfBookRepository
{
    Task<Dictionary<Guid, ShelfBook>> GetExistingShelfBooksAsync(List<Guid> ids, string userId);
    void AddShelfBook(ShelfBook shelfBook);
    Task<List<ShelfBook>> GetUpdatedShelfBooksAsync(string userId, long lastRowVersion);
    Task<bool> HasUpdatesAsync(string userId, long lastRowVersion);
    Task DeleteAllByUserAsync(string userId);
}