using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface ISyncRepository
{
    Task<Dictionary<Guid, MemberBook>> GetExistingMemberBooksAsync(List<Guid> ids, string userId);
    Task<HashSet<string>> GetValidIsbnsAsync(List<string> isbns);
    void AddMemberBook(MemberBook memberBook);
    Task<List<MemberBook>> GetUpdatedMemberBooksAsync(string userId, long lastRowVersion);

    Task<Dictionary<Guid, Bookshelf>> GetExistingBookshelvesAsync(List<Guid> ids, string userId);
    void AddBookshelf(Bookshelf bookshelf);
    Task<List<Bookshelf>> GetUpdatedBookshelvesAsync(string userId, long lastRowVersion);

    Task<HashSet<Guid>> GetOwnedBookshelfIdsAsync(List<Guid> bookshelfIds, string userId);
    Task<Dictionary<Guid, Shelf>> GetExistingShelvesAsync(List<Guid> ids, string userId);
    void AddShelf(Shelf shelf);
    Task<List<Shelf>> GetUpdatedShelvesAsync(string userId, long lastRowVersion);

    Task<HashSet<Guid>> GetOwnedShelfIdsAsync(List<Guid> shelfIds, string userId);
    Task<HashSet<Guid>> GetOwnedMemberBookIdsAsync(List<Guid> memberBookIds, string userId);
    Task<Dictionary<Guid, ShelfBook>> GetExistingShelfBooksAsync(List<Guid> ids, string userId);
    void AddShelfBook(ShelfBook shelfBook);
    Task<List<ShelfBook>> GetUpdatedShelfBooksAsync(string userId, long lastRowVersion);
}