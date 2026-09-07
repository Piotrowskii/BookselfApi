namespace Bookself.DTOs;

public class MemberFriendDto
{
    public required string Id { get; set; }
    public required string DisplayName { get; set; }
    public string? ImageUrl { get; set; }
    public string? Description { get; set; }
    public string? CountryCode { get; set; }
    public DateTime ModifiedAt { get; set; }
}