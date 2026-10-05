using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class AchievementService(IUnitOfWork unitOfWork, ILogger<AchievementService> logger) : IAchievementService
{
    private static readonly (AchievementType Type, int Books)[] BookMilestones =
    [
        (AchievementType.Read1, 1),
        (AchievementType.Read10, 10),
        (AchievementType.Read50, 50),
        (AchievementType.Read100, 100),
        (AchievementType.Read200, 200),
        (AchievementType.Read300, 300),
        (AchievementType.Read500, 500),
        (AchievementType.Read1000, 1000),
    ];

    private static readonly (AchievementType Type, int Years)[] AccountMilestones =
    [
        (AchievementType.Account1Year, 1),
        (AchievementType.Account2Years, 2),
        (AchievementType.Account3Years, 3),
        (AchievementType.Account4Years, 4),
        (AchievementType.Account5Years, 5),
    ];

    public async Task EvaluateAsync(string memberId)
    {
        var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(memberId);
        if (member == null) return;

        var earned = await unitOfWork.AchievementRepository.GetEarnedTypeAsync(memberId);
        var now = DateTime.UtcNow;
        var newAchievements = new List<MemberAchievement>();

        var readCount = await unitOfWork.MemberBookRepository.CountReadBooksAsync(memberId);
        foreach (var (type, books) in BookMilestones)
        {
            if (readCount >= books && !earned.Contains(type))
                newAchievements.Add(new MemberAchievement { MemberId = memberId, Type = type, EarnedAt = now });
        }

        foreach (var (type, years) in AccountMilestones)
        {
            var anniversary = member.Created.AddYears(years);
            if (now >= anniversary && !earned.Contains(type))
                newAchievements.Add(new MemberAchievement { MemberId = memberId, Type = type, EarnedAt = anniversary });
        }

        if (newAchievements.Count == 0) return;
        
        unitOfWork.AchievementRepository.AddRange(newAchievements);

        try
        {
            await unitOfWork.Complete();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to save achievements for member {MemberId", memberId);
        }
    }
}