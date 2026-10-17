using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IShelfRepository
{
    Task<Dictionary<Guid, Shelf>> GetExistingShelvesAsync(List<Guid> ids, string userId);
    void AddShelf(Shelf shelf);
    Task<List<Shelf>> GetUpdatedShelvesAsync(string userId, long lastRowVersion);
    Task<HashSet<Guid>> GetOwnedShelfIdsAsync(List<Guid> shelfIds, string userId);
    Task<bool> HasUpdatesAsync(string userId, long lastRowVersion);
    Task DeleteAllByUserAsync(string userId);
}