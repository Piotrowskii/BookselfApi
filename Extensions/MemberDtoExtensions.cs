using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Extensions;

public static class MemberDtoExtensions
{
    public static MemberDto ToDto(this Member member)
    {
        return new MemberDto
        {
            Id = member.Id,
            DisplayName = member.DisplayName,
            ImageUrl = member.ImageUrl,
            Description = member.Description,
            Country = member.Country,
            Created = member.Created
        };
    }
}