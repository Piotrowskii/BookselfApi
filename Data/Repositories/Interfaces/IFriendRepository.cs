using Bookself.DTOs;
using Bookself.Entities;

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

}