using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class FriendRepository(AppDbContext context) : IFriendRepository
{
    public async Task<MemberFriend?> FindAnyRelationshipAsync(string memberId, string friendId)
    {
        return await context.MemberFriends
            .FirstOrDefaultAsync(x =>
                (x.MemberId == memberId && x.FriendId == friendId) ||
                (x.MemberId == friendId && x.FriendId == memberId));
    }

    public async Task<MemberFriend?> GetPendingRequestAsync(string requesterId, string targetId)
    {
        return await context.MemberFriends
            .FirstOrDefaultAsync(x => x.MemberId == requesterId
            && x.FriendId == targetId
            && x.FriendshipStatus == FriendshipStatus.pending);
    }

    public async Task<List<MemberFriend>> GetRelationshipsBetweenAsync(string userId, string otherId)
    {
        return await context.MemberFriends
            .Where(x => (x.MemberId == userId && x.FriendId == otherId) ||
            (x.MemberId == otherId && x.FriendId == userId))
            .ToListAsync() ;
    }

    public void AddFriendRequest(MemberFriend memberFriend)
    {
        context.MemberFriends.Add(memberFriend);
    }

    public void RemoveRange(IEnumerable<MemberFriend> relationships)
    {
        context.MemberFriends.RemoveRange(relationships);
    }

    public async Task<List<MemberFriendDto>> GetFriendsAsync(string userId)
    {
        return await context.MemberFriends
            .Where(x => x.MemberId == userId && x.FriendshipStatus == FriendshipStatus.accepted)
            .Select (x => new MemberFriendDto
            {
                Id = x.FriendId,
                DisplayName = x.Friend.DisplayName,
                ImageUrl = x.Friend.ImageUrl,
                Country = x.Friend.Country,
                Description = x.Friend.Description,
                ModifiedAt = x.ModifiedAt
            })
            .ToListAsync();
    }

    public async Task<List<MemberFriendDto>> GetPendingRequestsAsync(string userId)
    {
        return await context.MemberFriends
            .Where(x => x.FriendId == userId && x.FriendshipStatus == FriendshipStatus.pending)
            .Select(x => new MemberFriendDto
            {
                              Id = x.Member.Id,
                DisplayName = x.Member.DisplayName,
                ImageUrl = x.Member.ImageUrl,
                Country = x.Member.Country,
                Description = x.Member.Description,
                ModifiedAt = x.ModifiedAt
            })
            .ToListAsync();
    }
}