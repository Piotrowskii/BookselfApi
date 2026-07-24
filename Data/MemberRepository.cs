using Bookself.Entities;
using Bookself.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data;

public class MemberRepository(AppDbContext context) : IMemberRepository
{
    public async Task<Member?> GetMemberByIdAsync(string id)
    {
        return await context.Members.FindAsync(id);
    }

    public async Task<IReadOnlyList<Member>> GetMembersAsync(string displayName, string currentMemberId)
    {
        var query = context.Members.Where(m => m.Id != currentMemberId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            var searchedName = displayName.ToLower();
            query = query.Where(m => m.DisplayName.ToLower().Contains(searchedName));
        }

        query = query.Take(50);

        return await query.ToListAsync();
    }
}