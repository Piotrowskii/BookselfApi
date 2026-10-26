using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Helpers;

public enum AccessScope
{
    ProfileInfo,
    Library
}

public static class MemberAccess
{
    public static bool CanView(string viewerId, string targetId, MemberPreferences? targetPreferences,
        AccessScope scope)
    {
        if (viewerId == targetId) return true;

        var visibility = targetPreferences?.ProfileVisibility ?? ProfileVisibility.CanViewAll;

        return scope switch
        {
            AccessScope.Library => visibility == ProfileVisibility.CanViewAll,
            AccessScope.ProfileInfo => visibility != ProfileVisibility.CantViewLibraryAndProfileInfo,
            _ => false
        };
    }
}