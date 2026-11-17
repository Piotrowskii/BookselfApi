using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Bookself.Services.Interfaces;

namespace Bookself.Controllers;

[Authorize]
public class FriendsController(IUnitOfWork unitOfWork, IAchievementService achievementService) : BaseApiController
{
    [HttpPost("request/{targetId}")]
    public async Task<ActionResult> SendFriendRequest(string targetId)
    {
        var currentUserId = User.GetMemberId();

        if (currentUserId == targetId)
            return BadRequest("You can't add yourself to friends.");

        var targetMember = await unitOfWork.MemberRepository.GetMemberByIdAsync(targetId);
        if (targetMember == null)
            return NotFound("User not found.");

        var existingRelationship = await unitOfWork.FriendRepository.FindAnyRelationshipAsync(currentUserId, targetId);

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

        unitOfWork.FriendRepository.AddFriendRequest(friendRequest);

        if (await unitOfWork.Complete()) return Ok();

        return BadRequest("Failed to send friend request.");
    }

    /// <summary>
    /// Accepts friend request and creates a mirror request.
    /// </summary>
    /// <remarks>
    /// Function changes the status of the original friend request to "accepted" and creates a mirror request.
    /// </remarks>
    /// <param name="requesterId">ID of a user (MemberId) who sent the request.</param>
    /// <returns>
    /// <list type="bullet">
    /// <item><b>200 Ok</b> - when friend request is successfully accepted.</item>
    /// <item><b>404 Not Found</b> - when no friend request was found from the given user.</item>
    /// <item><b>400 Bad Request</b> - in case of an issue while saving changes in the database.</item>
    /// </list>
    /// </returns>
    [HttpPost("accept/{requesterId}")]
    public async Task<ActionResult> AcceptFriendRequest(string requesterId)
    {
        var currentUserId = User.GetMemberId();

        var friendRequest = await unitOfWork.FriendRepository.GetPendingRequestAsync(requesterId, currentUserId);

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

        unitOfWork.FriendRepository.AddFriendRequest(acceptedFriendship);

        if (await unitOfWork.Complete())
        {
            await achievementService.EvaluateAsync(currentUserId);
            await achievementService.EvaluateAsync(requesterId);
            return Ok();
        }

        return BadRequest("Failed to accept friend request.");
    }

    [HttpDelete("remove/{friendId}")]
    public async Task<ActionResult> RemoveFriendOrRequest(string friendId)
    {
        var currentUserId = User.GetMemberId();

        var relationships = await unitOfWork.FriendRepository.GetRelationshipsBetweenAsync(currentUserId, friendId);

        if (!relationships.Any())
            return NotFound("No relationship to delete.");

        unitOfWork.FriendRepository.RemoveRange(relationships);

        if (await unitOfWork.Complete()) return Ok();

        return BadRequest("Failed to remove friend/request.");
    }

    [HttpGet]
    public async Task<ActionResult<List<MemberFriendDto>>> GetFriends()
    {
        var currentUserId = User.GetMemberId();

        var friends = await unitOfWork.FriendRepository.GetFriendsAsync(currentUserId);

        return Ok(friends);
    }

    [HttpGet("requests")]
    public async Task<ActionResult<List<MemberFriendDto>>> GetPendingRequests()
    {
        var currentUserId = User.GetMemberId();

        var pendingRequests = await unitOfWork.FriendRepository.GetPendingRequestsAsync(currentUserId);

        return Ok(pendingRequests);
    }
}