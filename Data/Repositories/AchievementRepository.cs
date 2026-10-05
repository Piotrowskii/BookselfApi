using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class AchievementRepository(AppDbContext context) : IAchievementRepository
{
    public async Task<HashSet<AchievementType>> GetEarnedTypeAsync(string memberId)
    {
        return (await context.MemberAchievements
            .Where(a => a.MemberId == memberId)
            .Select(a => a.Type)
            .ToListAsync())
            .ToHashSet();
    }

    public void AddRange(IEnumerable<MemberAchievement> achievements)
    {
        context.MemberAchievements.AddRange(achievements);
    }
}