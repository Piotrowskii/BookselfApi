using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Extensions;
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

    public async Task<MemberProfileDto?> GetMemberProfileDetailsAsync(string userId)
    {
        var member = await context.Members.FirstOrDefaultAsync(m => m.Id == userId);
        if (member == null) return null;

        var baseQuery = context.MemberBooks
            .Where(mb => mb.MemberId == userId && mb.DeletedAt == null);

        var totalBooksCount = await baseQuery.CountAsync();
        var readBooksCount = await baseQuery.CountAsync(mb => mb.BookStatus == MemberBookStatus.Read);
        
        var recentlyAdded = (await baseQuery
            .OrderByDescending(mb => mb.AddedAt)
            .Take(5)
            .ToListAsync())
            .Select(MapToSummary)
            .ToList();

        var recentlyRead = (await baseQuery
            .Where(mb => mb.BookStatus == MemberBookStatus.Read)
            .OrderByDescending(mb => mb.UpdatedAt)
            .Take(5)
            .ToListAsync())
            .Select(MapToSummary)
            .ToList();

        var recentlyFavourited = (await baseQuery
            .Where(mb => mb.FavouriteStatus == FavouriteStatus.Favourite)
            .OrderByDescending(mb => mb.UpdatedAt)
            .Take(5)
            .ToListAsync())
            .Select(MapToSummary)
            .ToList();

        var superFavourites = (await baseQuery
            .Where(mb => mb.FavouriteStatus == FavouriteStatus.SuperFavourite)
            .OrderByDescending(mb => mb.UpdatedAt)
            .Take(5)
            .ToListAsync())
            .Select(MapToSummary)
            .ToList();
        
        var currentlyReading = (await baseQuery
            .Where(mb => mb.BookStatus == MemberBookStatus.Reading)
            .OrderByDescending(mb => mb.UpdatedAt)
            .Take(5)
            .ToListAsync())
            .Select(MapToSummary)
            .ToList();

        var topAuthors = await baseQuery
            .Where(mb => mb.BookStatus == MemberBookStatus.Read)
            .SelectMany(mb => mb.Authors)
            .GroupBy(author => author)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(3)
            .ToListAsync();

        var achievements = await context.MemberAchievements
            .Where(a => a.MemberId == userId)
            .OrderByDescending(a => a.EarnedAt)
            .Select(a => new AchievementDto
            {
                Type = a.Type,
                EarnedAt = a.EarnedAt
            })
            .ToListAsync();
        
        return new MemberProfileDto()
        {
            MemberId = userId,
            TotalBooksCount = totalBooksCount,
            ReadBooksCount = readBooksCount,
            TopAuthors = topAuthors,
            RecentlyAddedBooks = recentlyAdded,
            RecentlyRead = recentlyRead,
            recentlyFavourited = recentlyFavourited,
            SuperFavourites = superFavourites,
            CurrentlyReading = currentlyReading,
            Achievements = achievements
        };
    }

    private static BookProfileSummaryDto MapToSummary(MemberBook mb)
    {
        return new BookProfileSummaryDto()
        {
            Id = mb.Id,
            Isbn = mb.Isbn,
            Title = mb.Title,
            Authors = mb.Authors,
            AddedAt = mb.AddedAt,
            UpdatedAt = mb.UpdatedAt,
        };
    }

    public async Task<int> CountReadBooksAsync(string userId)
    {
        return await context.MemberBooks
            .CountAsync(mb => mb.MemberId == userId
                              && mb.DeletedAt == null
                              && mb.BookStatus == MemberBookStatus.Read);
    }

    public async Task<int> CountFavouriteBooksAsync(string userId)
    {
        return await context.MemberBooks
            .CountAsync(mb => mb.MemberId == userId
                              && mb.DeletedAt == null
                              && mb.FavouriteStatus == FavouriteStatus.Favourite);
    }

    public async Task<int> CountAbandonedBooksAsync(string userId)
    {
        return await context.MemberBooks
            .CountAsync(mb => mb.MemberId == userId
                              && mb.DeletedAt == null
                              && mb.BookStatus == MemberBookStatus.Abandoned);
    }

    public async Task<int> CountCollectionBooksAsync(string userId)
    {
        return await context.MemberBooks
            .CountAsync(mb => mb.MemberId == userId
                              && mb.DeletedAt == null
                              && mb.BookStatus != MemberBookStatus.Removed);
    }

    public async Task<int> CountUnreadBooksAsync(string userId)
    {
        return await context.MemberBooks
            .CountAsync(mb => mb.MemberId == userId
                              && mb.DeletedAt == null
                              && mb.BookStatus == MemberBookStatus.Unread);
    }

    public async Task<int> CountDistinctAuthorsAsync(string userId)
    {
        return await context.MemberBooks
            .Where(mb => mb.MemberId == userId
                         && mb.DeletedAt == null
                         && mb.BookStatus != MemberBookStatus.Removed)
            .SelectMany(mb => mb.Authors)
            .Distinct()
            .CountAsync();
    }

    public async Task<int> GetMaxReadBooksBySameAuthorAsync(string userId)
    {
        var counts = await context.MemberBooks
            .Where(mb => mb.MemberId == userId
                         && mb.DeletedAt == null
                         && mb.BookStatus == MemberBookStatus.Read)
            .SelectMany(mb => mb.Authors)
            .GroupBy(author => author)
            .Select(g => g.Count())
            .OrderByDescending(c => c)
            .Take(1)
            .ToListAsync();

        return counts.FirstOrDefault();
    }

    public async Task<bool> HasUpdatesAsync(string userId, long lastRowVersion)
    {
        return await context.MemberBooks
            .AnyAsync(mb => mb.MemberId == userId && mb.RowVersion > lastRowVersion);
    }

    public async Task DeleteAllByUserAsync(string userId)
    {
        await context.MemberBooks
            .Where(mb => mb.MemberId == userId)
            .ExecuteDeleteAsync();
    }
}