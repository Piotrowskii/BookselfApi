using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Data.Repositories.Interfaces;

public interface IAchievementRepository
{
    Task<HashSet<AchievementType>> GetEarnedTypeAsync(string memberId);
    void AddRange(IEnumerable<MemberAchievement> achievements);
}