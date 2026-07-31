using System.ComponentModel.DataAnnotations;

namespace Bookself.Entities;

/// <summary>
/// Members do not have a preferences by default. If none exists,
/// the application uses the default Public visibility settings.
/// Preferences are created only when the member updates their preferences.
/// </summary>
public class MemberPreferences
{
    [Key]
    public required string MemberId { get; set; }
    public VisibilityLevel ProfileVisibility { get; set; } = VisibilityLevel.Public;
    public VisibilityLevel LibraryVisibility { get; set; } = VisibilityLevel.Public;
    
    //nav
    public Member Member { get; set; } = null!;
}