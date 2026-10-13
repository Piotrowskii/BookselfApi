using Bookself.Entities.Enums;

namespace Bookself.Entities;

public class MemberAchievement
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public AchievementType Type { get; set; }
    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;
    
    //nav
    public required string MemberId { get; set; }
    public Member Member { get; set; } = null;
}