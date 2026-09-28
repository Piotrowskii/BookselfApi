using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class BookCoverRepository(AppDbContext context) : IBookCoverRepository
{
    public void Add(BookCover cover)
    {
        context.BookCovers.Add(cover);
    }

    public async Task<List<BookCover>> GetByIsbnAsync(string isbn)
    {
        return await context.BookCovers
            .Where(c => c.Isbn == isbn)
            .ToListAsync();
    }
}