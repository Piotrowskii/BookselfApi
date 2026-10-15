using Bookself.Entities;
using Bookself.DTOs;

namespace Bookself.Data.Repositories.Interfaces;

public interface IMemberBookRepository
{
    Task<Dictionary<Guid, MemberBook>> GetExistingMemberBooksAsync(List<Guid> ids, string userId);
    Task<HashSet<string>> GetValidIsbnsAsync(List<string> isbns);
    void AddMemberBook(MemberBook memberBook);
    Task<List<MemberBook>> GetUpdatedMemberBooksAsync(string userId, long lastRowVersion);
    Task<HashSet<Guid>> GetOwnedMemberBookIdsAsync(List<Guid> memberBookIds, string userId);
    Task<MemberProfileDto?> GetMemberProfileDetailsAsync(string userId);
    Task<int> CountReadBooksAsync(string userId);
    Task<int> CountFavouriteBooksAsync(string userId);
    Task<int> CountAbandonedBooksAsync(string userId);
    Task<int> CountCollectionBooksAsync(string userId);
    Task<int> CountUnreadBooksAsync(string userId);
    Task<int> CountDistinctAuthorsAsync(string userId);
    Task<int> GetMaxReadBooksBySameAuthorAsync(string userId);
    Task<bool> HasUpdatesAsync(string userId, long lastRowVersion);
    Task DeleteAllByUserAsync(string userId);
}