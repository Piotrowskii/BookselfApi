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

            return Ok(members.Select(m => m.ToDto()).ToList());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Member>> GetMember(string id)
        {
            var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(id);

            if (member == null) return NotFound();

            return Ok(member.ToDto());
        }

        [HttpPut]
        public async Task<ActionResult<Member>> UpdateMember(MemberUpdateDto memberUpdateDto)
        {
            var memberId = User.GetMemberId();
            var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(memberId);
            if (member == null) return BadRequest("Could not get member");
            
            member.DisplayName = string.IsNullOrWhiteSpace(memberUpdateDto.DisplayName) 
                ? member.DisplayName 
                : memberUpdateDto.DisplayName.Trim();
            
            member.Description = string.IsNullOrWhiteSpace(memberUpdateDto.Description) 
                ? null 
                : memberUpdateDto.Description.Trim();
        
            member.CountryCode = string.IsNullOrWhiteSpace(memberUpdateDto.CountryCode) 
                ? null 
                : memberUpdateDto.CountryCode.Trim().ToUpper();
            
            if (await unitOfWork.Complete()) return Ok(member.ToDto());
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
            
            profileData.FriendshipStatus = await unitOfWork.FriendRepository.GetFriendConnectionStatusAsync(currentMemberId, id);
            
            return Ok(profileData);
        }
    }
}