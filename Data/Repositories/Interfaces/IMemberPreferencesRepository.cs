using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IMemberPreferencesRepository
{
    Task<MemberPreferences?> GetByMemberIdAsync(string memberId);
    void Add(MemberPreferences preferences);
}