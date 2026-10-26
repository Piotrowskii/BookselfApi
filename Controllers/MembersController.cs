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
using Bookself.Data.Repositories;
using Bookself.Helpers;
using Microsoft.AspNetCore.RateLimiting;

namespace Bookself.Controllers
{
    [Authorize]
    public class MembersController(IUnitOfWork unitOfWork, IPhotoService photoService, ILogger<MembersController> logger, IBookService bookService, IAchievementService achievementService) : BaseApiController
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<Member>>> GetMembers([FromQuery] string displayName)
        {
            var currentMemberId = User.GetMemberId();

            var members = await unitOfWork.MemberRepository.GetMembersAsync(displayName, currentMemberId);
            var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdsAsync(members.Select(m => m.Id));

            return Ok(members.Select(m => m.ToDto(prefs.GetValueOrDefault(m.Id))).ToList());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Member>> GetMember(string id)
        {
            var member = await unitOfWork.MemberRepository.GetMemberByIdAsync(id);

            if (member == null) return NotFound();

            var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(id);
            if (!MemberAccess.CanView(User.GetMemberId(), id, prefs, AccessScope.ProfileInfo))
                return Forbid();

            return Ok(member.ToDto(prefs));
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

            if (await unitOfWork.Complete())
            {
                await achievementService.EvaluateAsync(memberId);
                return Ok(await ToDtoWithMemberPreferencesAsync(member));
            }
            return BadRequest("Failed to update member");
        }

        [HttpGet("{id}/library")]
        public async Task<ActionResult<MemberLibraryDto>> GetMemberLibrary(string id, [FromQuery] BookSourceLanguage? language)
        {
            var targetMember = await unitOfWork.MemberRepository.GetMemberByIdAsync(id);
            if (targetMember == null) return NotFound();

            var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(id);
            if (!MemberAccess.CanView(User.GetMemberId(), id, prefs, AccessScope.ProfileInfo))
                return Forbid();
            
            var bookshelves = await unitOfWork.BookshelfRepository.GetFullLibraryAsync(id);
            var books = await bookService.GetMergedBooksByIsbnAsync(bookshelves.GetIsbns(), language);

            var dto = new MemberLibraryDto()
            {
                MemberId = targetMember.Id,
                DisplayName = targetMember.DisplayName,
                ImageUrl = targetMember.ImageUrl,
                Bookshelves = bookshelves.Select(bs => bs.ToLibraryDto(books)).ToList()
            };

            return Ok(dto);
        }

        [HttpGet("preferences")]
        public async Task<ActionResult<MemberPreferencesDto>> GetPreferences()
        {
            var preferences = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(User.GetMemberId());
            return Ok(preferences.ToDto());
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
            preferences.PreferredLanguage = dto.PreferredLanguage;

            if (await unitOfWork.Complete()) return Ok(preferences.ToDto());

            return BadRequest("Failed to update preferences");
        }

        [HttpGet("{id}/profile")]
        public async Task<ActionResult<MemberProfileDto>> GetMemberProfileDetails(string id, [FromQuery] BookSourceLanguage? language)
        {
            var currentMemberId = User.GetMemberId();

            var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(id);
            if (!MemberAccess.CanView(currentMemberId, id, prefs, AccessScope.ProfileInfo))
                return Forbid();

            var profileData = await unitOfWork.MemberBookRepository.GetMemberProfileDetailsAsync(id);

            if (profileData == null)
            {
                return NotFound("Member not found");
            }

            var summaries = new[]
                {
                    profileData.RecentlyAddedBooks, profileData.RecentlyRead, profileData.recentlyFavourited,
                    profileData.CurrentlyReading, profileData.SuperFavourites
                }
                .SelectMany(x => x)
                .ToList();

            var books = await bookService.GetMergedBooksByIsbnAsync(
                summaries.Where(s => s.Isbn != null).Select(s => s.Isbn!).Distinct(), language);

            foreach (var s in summaries)
            {
                if (s.Isbn != null && books.TryGetValue(s.Isbn, out var b)) s.CoverUrl = b.CoverUrl;
            }

            profileData.FriendshipStatus = await unitOfWork.FriendRepository.GetFriendConnectionStatusAsync(currentMemberId, id);

            return Ok(profileData);
        }

        [HttpPost("photo")]
        [Consumes("multipart/form-data")]
        [EnableRateLimiting("PhotoUploadRateLimit")]
        public async Task<ActionResult<MemberDto>> UpdateProfilePhoto([FromForm] PhotoUploadDto request)
        {
            var file = request.File;

            if (file == null || file.Length == 0) return BadRequest("No photo uploaded.");

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest("File size cannot exceed 5 MB.");

            var allowedContentTypes = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!allowedContentTypes.Contains(file.ContentType))
                return BadRequest("Invalid file type. Only JPEG, PNG, and WEBP are allowed.");

            var member = await unitOfWork.MemberRepository.GetMemberForPhotoUpdate(User.GetMemberId());
            if (member == null) return NotFound("User not found.");

            var uploadResult = await photoService.AddPhotoAsync(file);
            if (uploadResult.Error != null) return BadRequest(uploadResult.Error.Message);

            var oldPublicId = member.Photo?.PublicId;
            
            unitOfWork.MemberRepository.RemovePhoto(member);
            unitOfWork.MemberRepository.AddPhoto(member, uploadResult.SecureUrl.AbsoluteUri, uploadResult.PublicId);

            try
            {
                await unitOfWork.Complete();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to save photo for member {MemberId}", member.Id);
                await photoService.DeletePhotoAsync(uploadResult.PublicId);
                return StatusCode(500, "An error occured while saving the photo to the database.");
            }

            await achievementService.EvaluateAsync(member.Id);

            if (oldPublicId != null)
            {
                var deleteResult = await photoService.DeletePhotoAsync(oldPublicId);
                if (deleteResult.Error != null)
                    logger.LogWarning("Could not delete old photo {PublicId}: {Message}", oldPublicId, deleteResult.Error.Message);
            }
            
            return Ok(await ToDtoWithMemberPreferencesAsync(member));
        }

        [HttpDelete("photo")]
        public async Task<ActionResult<MemberDto>> DeleteProfilePhoto()
        {
            var member = await unitOfWork.MemberRepository.GetMemberForPhotoUpdate(User.GetMemberId());
            if (member == null) return NotFound("User not found.");

            if (member.Photo == null || member.Photo.PublicId == null)
            {
                return BadRequest("No photo to delete.");
            }

            var publicId = member.Photo.PublicId;

            unitOfWork.MemberRepository.RemovePhoto(member);
            await unitOfWork.Complete();

            if (publicId != null)
            {
                var deleteResult = await photoService.DeletePhotoAsync(publicId);
                if (deleteResult.Error != null)
                    logger.LogWarning("Could not delete photo {PublicId}: {Message}", publicId, deleteResult.Error.Message);
            }
            
            return Ok(await ToDtoWithMemberPreferencesAsync(member));
        }
        
        private async Task<MemberDto> ToDtoWithMemberPreferencesAsync(Member member)
        {
            var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(member.Id);
            return member.ToDto(prefs);
        }
    }
}