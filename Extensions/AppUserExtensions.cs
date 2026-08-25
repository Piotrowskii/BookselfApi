using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Services.Interfaces;

namespace Bookself.Extensions;

public static class AppUserExtensions
{
    public static async Task<UserDto> ToDto(this AppUser user, ITokenService tokenService, string refreshToken)
    {
        return new UserDto
        {
            Id = user.Id,
            DisplayName = user.Member?.DisplayName ?? string.Empty,
            Email = user.Email!,
            ImageUrl = user.Member?.ImageUrl,
            Token = await tokenService.CreateToken(user),
            RefreshToken = refreshToken
        };
    }
}