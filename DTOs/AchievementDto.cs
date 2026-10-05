using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class AchievementDto
{
    public required AchievementType Type { get; set; }
    public required DateTime EarnedAt { get; set; }
}