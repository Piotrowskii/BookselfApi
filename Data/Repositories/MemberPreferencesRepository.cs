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
}