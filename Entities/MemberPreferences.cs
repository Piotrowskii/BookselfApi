using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Enums;

namespace Bookself.Entities;

/// <summary>
/// Members do not have a preferences by default. If none exists,
/// the application uses the default (CanViewAll, no preferred language).
/// Preferences are created only when the member updates their preferences or
/// registers with a preferred language.
/// </summary>
public class MemberPreferences
{
    [Key]
    public required string MemberId { get; set; }

    public ProfileVisibility ProfileVisibility { get; set; } = ProfileVisibility.CanViewAll;
    public BookSourceLanguage? PreferredLanguage { get; set; }
    
    //nav
    public Member Member { get; set; } = null!;
}