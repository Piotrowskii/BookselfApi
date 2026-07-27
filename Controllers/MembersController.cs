using Bookself.Entities;
using Bookself.Data;
using Bookself.Services.Interfaces;
using Bookself.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Bookself.Data.Repositories.Interfaces;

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
    }
}