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
}