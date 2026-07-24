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
        if (string.IsNullOrWhiteSpace(displayName)) return [];
        
        var searchedName = displayName.ToLower();

        var query = context.Members
            .Where(m => m.Id != currentMemberId)
            .Where(m => m.DisplayName.ToLower().Contains(searchedName))
            .Take(50);

        return await query.ToListAsync();
    }
}