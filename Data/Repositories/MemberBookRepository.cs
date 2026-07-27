using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class MemberBookRepository(AppDbContext context) : IMemberBookRepository
{
    public async Task<Dictionary<Guid, MemberBook>> GetExistingMemberBooksAsync(List<Guid> ids, string userId)
    {
        return await context.MemberBooks
            .Where(mb => ids.Contains(mb.Id) && mb.MemberId == userId)
            .ToDictionaryAsync(mb => mb.Id);
    }

    public async Task<HashSet<string>> GetValidIsbnsAsync(List<string> isbns)
    {
        return (await context.IsbnBooks
            .Where(b => isbns.Contains(b.Isbn))
            .Select(b => b.Isbn)
            .ToListAsync())
            .ToHashSet();
    }

    public void AddMemberBook(MemberBook memberBook)
    {
        context.MemberBooks.Add(memberBook);
    }

    public async Task<List<MemberBook>> GetUpdatedMemberBooksAsync(string userId, long lastRowVersion)
    {
        return await context.MemberBooks
            .Include(mb => mb.IsbnBook)
            .Where(mb => mb.MemberId == userId && mb.RowVersion > lastRowVersion)
            .ToListAsync();
    }

    public async Task<HashSet<Guid>> GetOwnedMemberBookIdsAsync(List<Guid> memberBookIds, string userId)
    {
        return (await context.MemberBooks
            .Where(mb => memberBookIds.Contains(mb.Id) && mb.MemberId == userId)
            .Select(mb => mb.Id)
            .ToListAsync())
            .ToHashSet();
    }
}