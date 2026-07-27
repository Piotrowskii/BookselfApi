using Bookself.Data.Repositories.Interfaces;
using Bookself.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data.Repositories;

public class IsbnBookRepository(AppDbContext context) : IIsbnBookRepository
{
    public async Task<IsbnBook?> GetByIsbnAsync(string isbn)
    {
        return await context.IsbnBooks.FirstOrDefaultAsync(b => b.Isbn == isbn);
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