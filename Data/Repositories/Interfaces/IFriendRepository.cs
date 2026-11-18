using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Data.Repositories.Interfaces;

public interface IFriendRepository
{
    Task<MemberFriend?> FindAnyRelationshipAsync(string memberId, string friendId);
    Task<MemberFriend?> GetPendingRequestAsync(string requesterId, string targetId);
    Task<List<MemberFriend>> GetRelationshipsBetweenAsync(string userId, string otherId);
    void AddFriendRequest(MemberFriend memberFriend);
    void RemoveRange(IEnumerable<MemberFriend> relationships);
    Task<List<MemberFriendDto>> GetFriendsAsync(string userId);
    Task<List<MemberFriendDto>> GetPendingRequestsAsync(string userId);
    Task<FriendConnectionStatus> GetFriendConnectionStatusAsync(string currentMemberId, string targetMemberId);
    Task<Dictionary<string, (FriendConnectionStatus Status, DateTime UpdatedAt)>> GetConnectionInfosAsync(
        string currentMemberId, IReadOnlyCollection<string> targetIds);
    Task<int> CountFriendsAsync(string userId);

}