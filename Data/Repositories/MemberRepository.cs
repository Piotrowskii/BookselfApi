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
            .Where(m => m.Id != currentMemberId)
            .Where(m => m.DisplayName.ToLower().Contains(searchedName))
            .Take(50);

        return await query.ToListAsync();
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
            .SingleOrDefaultAsync(x => x.Id == id);
    }

    public void AddPhoto(Photo photo)
    {
        context.Add(photo);
    }

    public void RemovePhoto(Photo photo)
    {
        context.Remove(photo);
    }
}