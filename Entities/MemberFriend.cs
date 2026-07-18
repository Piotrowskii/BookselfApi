using Bookself.Entities;

public class MemberFriend
{
    public required FriendshipStatus FriendshipStatus {get; set;}

    //nav
    public required string MemberId { get; set; }
    public Member Member { get; set; } = null!;

    public required string FriendId { get; set; }
    public Member Friend { get; set; } = null!;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
}