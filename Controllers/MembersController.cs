using Bookself.Entities;
using Bookself.Data;
using Bookself.Services.Interfaces;
using Bookself.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;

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
            var member = await unitOfWork.MemberRepository.GetMemberForUpdateAsync(memberId);
            if (member == null) return BadRequest("Could not get member");
            
            member.DisplayName = memberUpdateDto.DisplayName ?? member.DisplayName;
            member.Description = memberUpdateDto.Description ?? member.Description;
            member.Country = memberUpdateDto.Country ?? member.Country;
            
            unitOfWork.MemberRepository.Update(member);
            
            if (await unitOfWork.Complete()) return NoContent();
            return BadRequest("Failed to update member");
        }
    }
}