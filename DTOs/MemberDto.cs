using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class MemberDto
{
    public required string Id { get; set; }
    public required string DisplayName { get; set; }
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }
    public string? CountryCode { get; set; }
    public DateTime Created { get; set; }
    public MemberPreferencesDto Preferences { get; set; } = new();
    public FriendConnectionStatus FriendshipStatus { get; set; } = FriendConnectionStatus.None;
}