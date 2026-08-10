using Bookself.Entities;
using Bookself.Data;
using Bookself.Services.Interfaces;
using Bookself.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Bookself.Controllers
{
    [Authorize]
    public class MembersController(IUnitOfWork unitOfWork) : BaseApiController
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<Member>>> GetMembers([FromQuery] string displayName)
        {
            var currentMemberId = User.GetMemberId();

            var members = await unitOfWork.MemberRepository.GetMembersAsync(displayName, currentMemberId);

            return Ok(members);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Member>> GetMember(string id)
        {
            var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(id);

            if (member == null) return NotFound();

            return member;
        }

        [HttpPut]
        public async Task<ActionResult<Member>> UpdateMember(MemberUpdateDto memberUpdateDto)
        {
            var memberId = User.GetMemberId();
            var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(memberId);
            if (member == null) return BadRequest("Could not get member");
            
            member.DisplayName = memberUpdateDto.DisplayName ?? member.DisplayName;
            member.Description = memberUpdateDto.Description ?? member.Description;
            member.Country = memberUpdateDto.Country?.ToUpper() ?? member.Country;
            
            if (await unitOfWork.Complete()) return Ok(member);
            return BadRequest("Failed to update member");
        }

        [HttpGet("{id}/library")]
        public async Task<ActionResult<MemberLibraryDto>> GetMemberLibrary(string id)
        {
            // TODO: Member preferences are not implemented at the moment - every user can see everyone's library.
            
            var targetMember = await unitOfWork.MemberRepository.GetMemberByIdAsync(id);
            if (targetMember == null) return NotFound();

            var bookshelves = await unitOfWork.BookshelfRepository.GetFullLibraryAsync(id);

            var dto = new MemberLibraryDto()
            {
                MemberId = targetMember.Id,
                DisplayName = targetMember.DisplayName,
                ImageUrl = targetMember.ImageUrl,
                Bookshelves = bookshelves.Select(bs => bs.ToLibraryDto()).ToList()
            };
            
            return Ok(dto);
        }

        [HttpGet("preferences")]
        public async Task<ActionResult<MemberPreferencesDto>> GetPreferences()
        {
            var memberId = User.GetMemberId();
            
            var preferences = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(memberId);

            if (preferences == null)
            {
                return Ok(new MemberPreferencesDto());
            }

            return Ok(new MemberPreferencesDto
            {
                ProfileVisibility = preferences.ProfileVisibility,
                LibraryVisibility = preferences.LibraryVisibility
            });
        }

        [HttpPut("preferences")]
        public async Task<ActionResult<MemberPreferencesDto>> UpdatePreferences(MemberPreferencesDto dto)
        {
            var memberId = User.GetMemberId();

            var preferences = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(memberId);

            if (preferences == null)
            {
                preferences = new MemberPreferences { MemberId = memberId };
                unitOfWork.MemberPreferencesRepository.Add(preferences);
            }

            preferences.ProfileVisibility = dto.ProfileVisibility;
            preferences.LibraryVisibility = dto.LibraryVisibility;

            if (await unitOfWork.Complete()) return Ok(dto);

            return BadRequest("Failed to update preferences");
        }

        [HttpGet("{id}/profile")]
        public async Task<ActionResult<MemberProfileDto>> GetMemberProfileDetails(string id)
        {
            var currentMemberId = User.GetMemberId();
            
            var profileData = await unitOfWork.MemberBookRepository.GetMemberProfileDetailsAsync(id);

            if (profileData == null)
            {
                return NotFound("Member not found");
            }
            
            profileData.FriendshipStatus = await GetFriendConnectionStatusAsync(currentMemberId, id);
            
            return Ok(profileData);
        }

        private async Task<FriendConnectionStatus> GetFriendConnectionStatusAsync(string currentMemberId, string targetMemberId)
        {
            if (currentMemberId == targetMemberId) return FriendConnectionStatus.Self;
            
            var relationship = await unitOfWork.FriendRepository.FindAnyRelationshipAsync(currentMemberId, targetMemberId);

            if (relationship == null) return FriendConnectionStatus.None;

            return relationship.FriendshipStatus switch
            {
                FriendshipStatus.accepted => FriendConnectionStatus.Friends,
                FriendshipStatus.pending when relationship.MemberId == currentMemberId => FriendConnectionStatus.PendingSentByMe,
                FriendshipStatus.pending => FriendConnectionStatus.PendingReceived,
                _ => FriendConnectionStatus.None
            };
        }
    }
}