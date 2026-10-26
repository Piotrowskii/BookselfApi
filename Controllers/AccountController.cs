using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Services.Interfaces;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Controllers;

public class AccountController(UserManager<AppUser> userManager, ITokenService tokenService, IUnitOfWork unitOfWork) : BaseApiController
{
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterDto registerDto)
    {
        var displayName = registerDto.DisplayName.Trim();
        var email = registerDto.Email.Trim();
        
        if (await unitOfWork.MemberRepository.DisplayNameExistsAsync(registerDto.DisplayName))
        {
            ModelState.AddModelError("identity", "This display name is already taken.");
            return ValidationProblem();
        }
        
        var user = new AppUser
        {
            Email = email,
            UserName = email,
        };

        user.Member = new Member
        {
            Id = user.Id,
            DisplayName = displayName,
            CountryCode = registerDto.CountryCode?.ToUpper()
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

        if (registerDto.PreferredLanguage != null)
        {
            unitOfWork.MemberPreferencesRepository.Add(new MemberPreferences
            {
                MemberId = user.Id,
                PreferredLanguage = registerDto.PreferredLanguage
            });
            await unitOfWork.Complete();
        }

        var refreshToken = await GenerateAndSaveRefreshTokenAsync(user);
        
        return await user.ToDto(tokenService, refreshToken);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login(LoginDto loginDto)
    {
        var email = loginDto.Email.Trim();
        
        var user = await userManager.Users.Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user == null) return Unauthorized("Wrong email or password.");

        var result = await userManager.CheckPasswordAsync(user, loginDto.Password);

        if (!result) return Unauthorized("Wrong email or password.");

        var refreshToken = await GenerateAndSaveRefreshTokenAsync(user);

        return await user.ToDto(tokenService, refreshToken);
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<UserDto>> RefreshToken(RefreshTokenDto refreshTokenDto)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenDto.RefreshToken)) return Unauthorized();
        
        var user = await userManager.Users.Include(u => u.Member)
            .FirstOrDefaultAsync(x => x.RefreshToken == refreshTokenDto.RefreshToken && x.RefreshTokenExpiry > DateTime.UtcNow);
        
        if (user == null) return Unauthorized();

        var refreshToken = await GenerateAndSaveRefreshTokenAsync(user);
        
        return await user.ToDto(tokenService, refreshToken);
    }

    private async Task<string> GenerateAndSaveRefreshTokenAsync(AppUser user)
    {
        var refreshToken = tokenService.GenerateRefreshToken();
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(30);
        await userManager.UpdateAsync(user);
        
        return refreshToken;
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

        return Ok();
    }

    [HttpGet("check-username")]
    public async Task<ActionResult<bool>> CheckUsernameAvailability([FromQuery] string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return BadRequest("Display name cannot be empty.");
        }

        var exists = await unitOfWork.MemberRepository.DisplayNameExistsAsync(displayName);

        return Ok(!exists);
    }
}