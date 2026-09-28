using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IBookCoverRepository
{
    void Add(BookCover cover);
    Task<List<BookCover>> GetByIsbnAsync(string isbn);
}