using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Services.Interfaces;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Controllers;

public class AccountController(UserManager<AppUser> userManager, ITokenService tokenService, ILocationService locationService) : BaseApiController
{
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterDto registerDto)
    {
        var user = new AppUser
        {
            Email = registerDto.Email,
            UserName = registerDto.Email,
        };

        string? finalCountry = null;

        if (string.Equals(registerDto.Country, "NONE", StringComparison.OrdinalIgnoreCase))
        {
            finalCountry = null;
        }
        else if (string.IsNullOrEmpty(registerDto.Country))
        {
            var ipAddress = Request.HttpContext.Connection.RemoteIpAddress.ToString();
            
            // To test if detecting country via IP works:
            // 1. Comment the line above
            // 2. Uncomment any of the following lines:
            // var ipAddress = "8.8.8.8"; // Google servers (US)
            // var ipAddress = "146.255.90.0"; // (MK)
            // var ipAddress = "2.24.0.0"; // (DE)
            // var ipAddress = "115.146.126.0"; // (VN)

            finalCountry = await locationService.GetCountryCodeAsync(ipAddress);
        }
        else
        {
            finalCountry = registerDto.Country.ToUpper();
        }

        user.Member = new Member
        {
            Id = user.Id,
            DisplayName = registerDto.DisplayName,
            Country = finalCountry
        };

        var result = await userManager.CreateAsync(user, registerDto.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("identity", error.Description);
            }

            return ValidationProblem();
        }

        await userManager.AddToRoleAsync(user, "Member");

        await SetRefreshTokenCookie(user);
        
        return await user.ToDto(tokenService);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login(LoginDto loginDto)
    {
        var user = await userManager.Users.Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.Email == loginDto.Email);

        if (user == null) return Unauthorized("Invalid email");

        var result = await userManager.CheckPasswordAsync(user, loginDto.Password);

        if (!result) return Unauthorized("Invalid password");

        await SetRefreshTokenCookie(user);

        return await user.ToDto(tokenService);
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<UserDto>> RefreshToken()
    {
        var refreshToken = Request.Cookies["refreshToken"];
        if (refreshToken == null) return NoContent();

        var user = await userManager.Users.Include(u => u.Member)
            .FirstOrDefaultAsync(x => x.RefreshToken == refreshToken && x.RefreshTokenExpiry > DateTime.UtcNow);

            if (user == null) return Unauthorized();

            await SetRefreshTokenCookie(user);

            return await user.ToDto(tokenService);
    }

    private async Task SetRefreshTokenCookie(AppUser user)
    {
        var refreshToken = tokenService.GenerateRefreshToken();
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(7);
        await userManager.UpdateAsync(user);

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTime.UtcNow.AddDays(7)
        };

        Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult> Logout()
    {
        await userManager.Users
            .Where(x => x.Id == User.GetMemberId())
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RefreshToken, _ => null)
            .SetProperty(x => x.RefreshTokenExpiry, _ => null)
            );

        Response.Cookies.Delete("refreshToken");

        return Ok();
    }
}