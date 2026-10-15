using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IBookshelfRepository
{
    Task<Dictionary<Guid, Bookshelf>> GetExistingBookshelvesAsync(List<Guid> ids, string userId);
    void AddBookshelf(Bookshelf bookshelf);
    Task<List<Bookshelf>> GetUpdatedBookshelvesAsync(string userId, long lastRowVersion);
    Task<HashSet<Guid>> GetOwnedBookshelfIdsAsync(List<Guid> bookshelfIds, string userId);
    Task<List<Bookshelf>> GetFullLibraryAsync(string memberId);
    Task<List<BookshelfNameDto>> GetBookshelfNamesAsync(string memberId);
    Task<Bookshelf?> GetBookshelfByIdAsync(Guid id, string memberId);
    Task<bool> HasUpdatesAsync(string userId, long lastRowVersion);
    Task DeleteAllByUserAsync(string userId);
}