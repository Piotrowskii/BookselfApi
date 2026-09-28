using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class IsbnBookRepository(AppDbContext context) : IIsbnBookRepository
{
    public async Task<List<IsbnBook>> GetVariantsByIsbnAsync(string isbn)
    {
        return await context.IsbnBooks
            .Include(b => b.Covers)
            .Where(b => b.Isbn == isbn)
            .ToListAsync();
    }

    public async Task<List<IsbnBook>> SearchByTitleAsync(string title, int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        
        var searchedTitle = title.Trim().ToLower();

        return await context.IsbnBooks
            .Include(b => b.Covers)
            .Where(b => b.Title.ToLower().Contains(searchedTitle))
            .OrderBy(b => b.Title)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<Dictionary<string, Guid>> GetPreferredVariantIdsAsync(IEnumerable<string> isbns)
    {
        var isbnList = isbns.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct().ToList();
        if (isbnList.Count == 0) return new Dictionary<string, Guid>();
        
        var candidates = await context.IsbnBooks
            .Where(b => isbnList.Contains(b.Isbn))
            .Select(b => new { b.Isbn, b.Id, b.Sources })
            .ToListAsync();

        return candidates
            .GroupBy(b => b.Isbn)
            .ToDictionary(
                g => g.Key,
                g => (g.FirstOrDefault(x => x.Sources.Any(s => s.GetLanguage() == BookSourceLanguage.Polish)) ??
                      g.First()).Id);
    }

    public void Add(IsbnBook book)
    {
        context.IsbnBooks.Add(book);
    }

    public void Detach(IsbnBook book)
    {
        context.Entry(book).State = EntityState.Detached;
    }
}