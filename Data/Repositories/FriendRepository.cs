using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Bookself.Entities.Enums;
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
        var relationships = await context.MemberFriends
            .AsNoTracking()
            .Where(x => x.MemberId == userId && x.FriendshipStatus == FriendshipStatus.accepted)
            .Include(x => x.Friend)
            .ThenInclude(f => f.Preferences)
            .ToListAsync();

        return relationships
            .Select(x => x.Friend.ToFriendDto(FriendConnectionStatus.Friends, x.ModifiedAt))
            .ToList();
    }

    public async Task<List<MemberFriendDto>> GetPendingRequestsAsync(string userId)
    {
        var relationships = await context.MemberFriends
            .AsNoTracking()
            .Where(x => x.FriendId == userId && x.FriendshipStatus == FriendshipStatus.pending)
            .Include(x => x.Member)
            .ThenInclude(m => m.Preferences)
            .ToListAsync();

        return relationships
            .Select(x => x.Member.ToFriendDto(FriendConnectionStatus.PendingReceived, x.ModifiedAt))
            .ToList();
    }

    public async Task<Dictionary<string, (FriendConnectionStatus Status, DateTime UpdatedAt)>> GetConnectionInfosAsync(
        string currentMemberId, IReadOnlyCollection<string> targetIds)
    {
        if (targetIds.Count == 0) return [];

        var relationships = await context.MemberFriends
            .AsNoTracking()
            .Where(x => (x.MemberId == currentMemberId && targetIds.Contains(x.FriendId)) ||
                        (x.FriendId == currentMemberId && targetIds.Contains(x.MemberId)))
            .ToListAsync();

        var result = new Dictionary<string, (FriendConnectionStatus Status, DateTime UpdatedAt)>();

        foreach (var r in relationships)
        {
            var otherId = r.MemberId == currentMemberId ? r.FriendId : r.MemberId;

            var status = r.FriendshipStatus switch
            {
                FriendshipStatus.accepted => FriendConnectionStatus.Friends,
                FriendshipStatus.pending when r.MemberId == currentMemberId => FriendConnectionStatus.PendingSentByMe,
                FriendshipStatus.pending => FriendConnectionStatus.PendingReceived,
                _ => FriendConnectionStatus.None
            };

            if (!result.ContainsKey(otherId) || status == FriendConnectionStatus.Friends)
                result[otherId] = (status, r.ModifiedAt);
        }

        return result;
    }
    
    public async Task<FriendConnectionStatus> GetFriendConnectionStatusAsync(string currentMemberId, string targetMemberId)
    {
        if (currentMemberId == targetMemberId) return FriendConnectionStatus.Self;

        var relationship = await FindAnyRelationshipAsync(currentMemberId, targetMemberId);

        if (relationship == null) return FriendConnectionStatus.None;

        return relationship.FriendshipStatus switch
        {
            FriendshipStatus.accepted => FriendConnectionStatus.Friends,
            FriendshipStatus.pending when relationship.MemberId == currentMemberId => FriendConnectionStatus.PendingSentByMe,
            FriendshipStatus.pending => FriendConnectionStatus.PendingReceived,
            _ => FriendConnectionStatus.None
        };
    }

    public async Task<Dictionary<string, FriendConnectionStatus>> GetFriendConnectionStatusesAsync(string currentMemberId, IReadOnlyCollection<string> targetIds)
    {
        if (targetIds.Count == 0) return [];
        
        var relationships = await context.MemberFriends
            .AsNoTracking()
            .Where(x => (x.MemberId == currentMemberId && targetIds.Contains(x.FriendId)) ||
                            (x.FriendId == currentMemberId && targetIds.Contains(x.MemberId)))
            .ToListAsync();
        
        var result = new Dictionary<string, FriendConnectionStatus>();

        foreach (var r in relationships)
        {
            var otherId = r.MemberId == currentMemberId ? r.FriendId : r.MemberId;

            var status = r.FriendshipStatus switch
            {
                FriendshipStatus.accepted => FriendConnectionStatus.Friends,
                FriendshipStatus.pending when r.MemberId == currentMemberId => FriendConnectionStatus.PendingSentByMe,
                FriendshipStatus.pending => FriendConnectionStatus.PendingReceived,
                _ => FriendConnectionStatus.None
            };
            
            if (!result.ContainsKey(otherId) || status == FriendConnectionStatus.Friends)
                result[otherId] = status;
        }
        return result;
    }

    public async Task<int> CountFriendsAsync(string userId)
    {
        return await context.MemberFriends
            .CountAsync(x => x.MemberId == userId && x.FriendshipStatus == FriendshipStatus.accepted);
    }
}