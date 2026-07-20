using Bookself.Data;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace Bookself.Controllers;

[Authorize]
public class FriendsController(AppDbContext context) : BaseApiController
{
    [HttpPost("request/{targetId}")]
    public async Task<ActionResult> SendFriendRequest(string targetId)
    {
        var currentUserId = User.GetMemberId();

        if (currentUserId == targetId)
            return BadRequest("You can't add yourself to friends.");

        var targetMember = await context.Members.FindAsync(targetId);
        if (targetMember == null)
            return NotFound("User not found.");

        var existingRelationship = await context.MemberFriends
            .FirstOrDefaultAsync(x =>
                (x.MemberId == currentUserId && x.FriendId == targetId) ||
                (x.MemberId == targetId && x.FriendId == currentUserId));

        if (existingRelationship != null)
        {
            if (existingRelationship.FriendshipStatus == FriendshipStatus.accepted)
                return BadRequest("You already are friends.");

            return BadRequest("Friend request already send.");
        }

        var friendRequest = new MemberFriend
        {
            MemberId = currentUserId!,
            FriendId = targetId,
            FriendshipStatus = FriendshipStatus.pending
        };

        context.MemberFriends.Add(friendRequest);

        if (await context.SaveChangesAsync() > 0) return Ok();

        return BadRequest("Failed to send friend request.");
    }

    [HttpPost("accept/{requesterId}")]
    public async Task<ActionResult> AcceptFriendRequest(string requesterId)
    {
        var currentUserId = User.GetMemberId();

        var friendRequest = await context.MemberFriends
            .FirstOrDefaultAsync(x => x.MemberId == requesterId
            && x.FriendId == currentUserId
            && x.FriendshipStatus == FriendshipStatus.pending);

        if (friendRequest == null)
            return NotFound("No pending friend requests found.");

        friendRequest.FriendshipStatus = FriendshipStatus.accepted;
        friendRequest.ModifiedAt = DateTime.UtcNow;

        var acceptedFriendship = new MemberFriend
        {
            MemberId = currentUserId!,
            FriendId = requesterId,
            FriendshipStatus = FriendshipStatus.accepted,
            ModifiedAt = DateTime.UtcNow
        };

        context.MemberFriends.Add(acceptedFriendship);

        if (await context.SaveChangesAsync() > 0) return Ok();

        return BadRequest("Failed to accept friend request.");
    }

    [HttpDelete("remove/{friendId}")]
    public async Task<ActionResult> RemoveFriendOrRequest(string friendId)
    {
        var currentUserId = User.GetMemberId();

        var relationships = await context.MemberFriends
            .Where(x => (x.MemberId == currentUserId && x.FriendId == friendId) ||
                (x.MemberId == friendId && x.FriendId == currentUserId))
            .ToListAsync();

        if (!relationships.Any())
            return NotFound("No relationship to delete.");

        context.MemberFriends.RemoveRange(relationships);

        if (await context.SaveChangesAsync() > 0) return Ok();

        return BadRequest("Failed to remove friend/request.");
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetFriends()
    {
        var currentUserId = User.GetMemberId();

        var friends = await context.MemberFriends
            .Where(x => x.MemberId == currentUserId && x.FriendshipStatus == FriendshipStatus.accepted)
            .Select(x => new MemberFriendDto
            {
                Id = x.FriendId,
                DisplayName = x.Friend.DisplayName,
                ImageUrl = x.Friend.ImageUrl,
                Country = x.Friend.Country,
                Description = x.Friend.Description,
                ModifiedAt = x.ModifiedAt
            })
            .ToListAsync();

        return Ok(friends);
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IEnumerable<object>>> GetPendingRequests()
    {
        var currentUserId = User.GetMemberId();

        var pendingRequests = await context.MemberFriends
            .Where(x => x.FriendId == currentUserId && x.FriendshipStatus == FriendshipStatus.pending)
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

        return Ok(pendingRequests);
    }
}