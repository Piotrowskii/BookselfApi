using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Extensions;

public static class MemberDtoExtensions
{
    public static MemberDto ToDto(this Member member)
    {
        return new MemberDto
        {
            Id = member.Id,
            DisplayName = member.DisplayName,
            ImageUrl = member.ImageUrl,
            Description = member.Description,
            CountryCode = member.CountryCode,
            Created = member.Created,
            Preferences = member.Preferences.ToDto()
        };
    }

    public static MemberFriendDto ToFriendDto(this Member member, FriendConnectionStatus status,
        DateTime? statusUpdatedAt)
    {
        return new MemberFriendDto
        {
            Id = member.Id,
            DisplayName = member.DisplayName,
            ImageUrl = member.ImageUrl,
            Description = member.Description,
            CountryCode = member.CountryCode,
            Created = member.Created,
            Preferences = member.Preferences.ToDto(),
            FriendshipStatus = status,
            FriendshipStatusModifiedAt = statusUpdatedAt
        };
    }
    
    public static MemberPreferencesDto ToDto(this MemberPreferences? preferences)
    {
        return preferences == null
            ? new MemberPreferencesDto()
            : new MemberPreferencesDto()
            {
                ProfileVisibility = preferences.ProfileVisibility,
                PreferredLanguage = preferences.PreferredLanguage
            };
    }
}