using System.ComponentModel.DataAnnotations;

namespace Bookself.Entities;

public class MemberPreferences
{
    [Key]
    public required string MemberId { get; set; }

    public Member Member { get; set; } = null!;
    
    public VisibilityLevel ProfileVisibility { get; set; } = VisibilityLevel.Public;
    public VisibilityLevel LibraryVisibility { get; set; } = VisibilityLevel.Public;
}