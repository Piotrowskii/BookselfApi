using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IIsbnBookRepository
{
    Task<List<IsbnBook>> GetVariantsByIsbnAsync(string isbn);
    Task<List<IsbnBook>> SearchByTitleAsync(string title, int limit = 20);
    Task<Dictionary<string, Guid>> GetPreferredVariantIdsAsync(IEnumerable<string> isbns);
    void Add(IsbnBook book);
    void Detach(IsbnBook book);
}