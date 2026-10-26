using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class MemberPreferencesRepository(AppDbContext context) : IMemberPreferencesRepository
{
    public async Task<MemberPreferences?> GetByMemberIdAsync(string memberId)
    {
        return await context.MemberPreferences.FirstOrDefaultAsync(p => p.MemberId == memberId);
    }

    public void Add(MemberPreferences preferences)
    {
        context.MemberPreferences.Add(preferences);
    }
    
    public async Task<Dictionary<string, MemberPreferences>> GetByMemberIdsAsync(IEnumerable<string> memberIds)
    {
        var ids = memberIds.Distinct().ToList();

        return await context.MemberPreferences
            .AsNoTracking()
            .Where(p => ids.Contains(p.MemberId))
            .ToDictionaryAsync(p => p.MemberId);
    }
}