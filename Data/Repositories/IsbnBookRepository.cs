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
            .Where(b => b.Isbn == isbn)
            .ToListAsync();
    }

    public async Task<IsbnBook?> GetVariantAsync(string isbn, BookSource source)
    {
        return await context.IsbnBooks
            .FirstOrDefaultAsync(b => b.Isbn == isbn && b.Source == source);
    }

    public async Task<List<IsbnBook>> GetVariantsByIsbnAsync(IEnumerable<string> isbns)
    {
        var list = isbns.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct().ToList();
        if (list.Count == 0) return [];
        
        return await context.IsbnBooks
            .AsNoTracking()
            .Where(b => list.Contains(b.Isbn))
            .ToListAsync();
    }

    public async Task<List<IsbnBook>> SearchByTitleAsync(string title, int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(title)) return [];
        
        var searchedTitle = title.Trim().ToLower();

        var isbns = await context.IsbnBooks
            .Where(b => b.Title.ToLower().Contains(searchedTitle))
            .Select(b => b.Isbn)
            .Distinct()
            .OrderBy(i => i)
            .Take(limit)
            .ToListAsync();
        
        return await context.IsbnBooks
            .AsNoTracking()
            .Where(b => isbns.Contains(b.Isbn))
            .ToListAsync();
    }

    public async Task<List<IsbnBook>> SearchByAuthorAsync(string author, int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(author)) return [];

        var escaped = author.Trim()
            .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        
        var isbns = await context.IsbnBooks
            .FromSqlInterpolated($"""
                SELECT * FROM "IsbnBooks"
                WHERE authors_search_text("Authors") LIKE '%' || lower({escaped}) || '%'
                """)
            .Select(b => b.Isbn)
            .Distinct()
            .OrderBy(i => i)
            .Take(limit)
            .ToListAsync();
        
        return await context.IsbnBooks
            .AsNoTracking()
            .Where(b => isbns.Contains(b.Isbn))
            .ToListAsync();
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