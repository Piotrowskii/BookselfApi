namespace Bookself.DTOs;

public class MemberPreferencesDto
{
    public VisibilityLevel ProfileVisibility { get; set; } = VisibilityLevel.Public;
    public VisibilityLevel LibraryVisibility { get; set; } = VisibilityLevel.Public;
}