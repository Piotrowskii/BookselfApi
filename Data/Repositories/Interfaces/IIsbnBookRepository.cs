using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.Data.Repositories.Interfaces;

public interface IIsbnBookRepository
{
    Task<List<IsbnBook>> GetVariantsByIsbnAsync(string isbn);
    Task<IsbnBook?> GetVariantAsync(string isbn, BookSource source);
    Task<List<IsbnBook>> GetVariantsByIsbnAsync(IEnumerable<string> isbns);
    Task<List<IsbnBook>> SearchByTitleAsync(string title, int limit = 20);
    Task<List<IsbnBook>> SearchByAuthorAsync(string author, int limit = 20);
    void Add(IsbnBook book);
    void Detach(IsbnBook book);
}