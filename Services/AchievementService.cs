using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class AchievementService(IUnitOfWork unitOfWork, ILogger<AchievementService> logger) : IAchievementService
{
    private const int NoUnreadMinBooks = 20;
    
    private static readonly (AchievementType Type, int Threshold)[] BookMilestones =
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

    private static readonly (AchievementType Type, int Threshold)[] FavouriteMilestones =
    [
        (AchievementType.Favourites1, 1),
        (AchievementType.Favourites10, 10),
        (AchievementType.Favourites25, 25),
        (AchievementType.Favourites50, 50),
    ];
    
    private static readonly (AchievementType Type, int Threshold)[] AbandonedMilestones =
    [
        (AchievementType.Abandoned1, 1),
        (AchievementType.Abandoned5, 5),
        (AchievementType.Abandoned10, 10),
        (AchievementType.Abandoned25, 25),
    ];

    private static readonly (AchievementType Type, int Threshold)[] CollectionMilestones =
    [
        (AchievementType.Collection10, 10),
        (AchievementType.Collection50, 50),
        (AchievementType.Collection100, 100),
        (AchievementType.Collection250, 250),
        (AchievementType.Collection500, 500),
        (AchievementType.Collection1000, 1000),
    ];

    private static readonly (AchievementType Type, int Threshold)[] FriendMilestones =
    [
        (AchievementType.Friends1, 1),
        (AchievementType.Friends5, 5),
        (AchievementType.Friends10, 10),
        (AchievementType.Friends25, 25),
    ];

    private static readonly (AchievementType Type, int Threshold)[] DistinctAuthorMilestones =
    [
        (AchievementType.Authors10, 10),
        (AchievementType.Authors25, 25),
        (AchievementType.Authors50, 50),
        (AchievementType.Authors100, 100),
    ];

    private static readonly (AchievementType Type, int Threshold)[] SameAuthorMilestones =
    [
        (AchievementType.SameAuthor3, 3),
        (AchievementType.SameAuthor5, 5),
        (AchievementType.SameAuthor10, 10),
        (AchievementType.SameAuthor20, 20),
    ];

    public async Task EvaluateAsync(string memberId)
    {
        var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(memberId);
        if (member == null) return;

        var earned = await unitOfWork.AchievementRepository.GetEarnedTypeAsync(memberId);
        var now = DateTime.UtcNow;
        var newAchievements = new List<MemberAchievement>();

        void Add(AchievementType type, DateTime? earnedAt = null) =>
            newAchievements.Add(new MemberAchievement
            {
                MemberId = memberId,
                Type = type,
                EarnedAt = earnedAt ?? now
            });

        async Task CheckMilestonesAsync((AchievementType Type, int Threshold)[] milestones, Func<Task<int>> getValue)
        {
            var pending = milestones.Where(m => !earned.Contains(m.Type)).ToList();
            if (pending.Count == 0) return;
            
            var value = await getValue();
            foreach (var (type, threshold) in pending)
            {
                if (value >= threshold) Add(type);
            }
        }

        int? collectionCount = null;
        async Task<int> GetCollectionCountAsync() =>
            collectionCount ??= await unitOfWork.MemberBookRepository.CountCollectionBooksAsync(memberId);
        
        await CheckMilestonesAsync(BookMilestones,
            () => unitOfWork.MemberBookRepository.CountReadBooksAsync(memberId));

        foreach (var (type, years) in AccountMilestones)
        {
            var anniversary = member.Created.AddYears(years);
            if (now >= anniversary && !earned.Contains(type))
                Add(type, anniversary);
        }
        
        await CheckMilestonesAsync(FavouriteMilestones,
            () => unitOfWork.MemberBookRepository.CountFavouriteBooksAsync(memberId));
        
        await CheckMilestonesAsync(AbandonedMilestones,
            () => unitOfWork.MemberBookRepository.CountAbandonedBooksAsync(memberId));
        
        await CheckMilestonesAsync(CollectionMilestones, GetCollectionCountAsync);
        
        await CheckMilestonesAsync(FriendMilestones,
            () => unitOfWork.FriendRepository.CountFriendsAsync(memberId));
        
        await CheckMilestonesAsync(DistinctAuthorMilestones,
            () => unitOfWork.MemberBookRepository.CountDistinctAuthorsAsync(memberId));
        
        await CheckMilestonesAsync(SameAuthorMilestones,
            () => unitOfWork.MemberBookRepository.GetMaxReadBooksBySameAuthorAsync(memberId));

        if (!earned.Contains(AchievementType.ProfileCompleted)
            && !string.IsNullOrWhiteSpace(member.ImageUrl)
            && !string.IsNullOrWhiteSpace(member.Description)
            && !string.IsNullOrWhiteSpace(member.CountryCode))
        {
            Add(AchievementType.ProfileCompleted);
        }

        if (!earned.Contains(AchievementType.NoUnreadBooks)
            && await GetCollectionCountAsync() >= NoUnreadMinBooks
            && await unitOfWork.MemberBookRepository.CountUnreadBooksAsync(memberId) == 0)
        {
            Add(AchievementType.NoUnreadBooks);
        }
        
        if (newAchievements.Count == 0) return;
        
        unitOfWork.AchievementRepository.AddRange(newAchievements);

        try
        {
            await unitOfWork.Complete();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to save achievements for member {MemberId}", memberId);
        }
    }
}