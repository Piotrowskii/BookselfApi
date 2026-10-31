using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class MemberRepository(AppDbContext context) : IMemberRepository
{
    public async Task<Member?> GetMemberByIdAsync(string id)
    {
        return await context.Members.FindAsync(id);
    }

    public async Task<IReadOnlyList<Member>> GetMembersAsync(string displayName, string currentMemberId)
    {
        if (string.IsNullOrWhiteSpace(displayName)) return [];

        var searchedName = displayName.Trim().ToLower();

        var query = context.Members
            .Include(m => m.Preferences)
            .Where(m => m.Id != currentMemberId)
            .Where(m => m.DisplayName.ToLower().Contains(searchedName))
            .Take(50);

        return await query.ToListAsync();
    }

    public async Task<Member?> GetMemberWithPreferencesAsync(string id)
    {
        return await context.Members
            .Include(m => m.Preferences)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<bool> DisplayNameExistsAsync(string displayName)
    {
        var normalizedDisplayName = displayName.Trim().ToLower();
        return await context.Members.AnyAsync(m => m.DisplayName.ToLower() == normalizedDisplayName);
    }

    public void Update(Member member)
    {
        context.Entry(member).State = EntityState.Modified;
    }

    public async Task<Member?> GetMemberForPhotoUpdate(string id)
    {
        return await context.Members
            .Include(x => x.Photo)
            .Include(x => x.Preferences)
            .SingleOrDefaultAsync(x => x.Id == id);
    }

    public Photo AddPhoto(Member member, string url, string publicId)
    {
        var photo = new Photo
        {
            Url = url,
            PublicId = publicId,
            MemberId = member.Id
        };

        context.Photos.Add(photo);
        member.Photo = photo;
        member.ImageUrl = url;

        return photo;
    }

    public void RemovePhoto(Member member)
    {
        if (member.Photo != null)
        {
            context.Photos.Remove(member.Photo);
        }
        
        member.Photo = null;
        member.ImageUrl = null;
    }
}