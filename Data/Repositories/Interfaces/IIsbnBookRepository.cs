using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IIsbnBookRepository
{
    Task<IsbnBook?> GetByIsbnAsync(string isbn);
    Task<IEnumerable<IsbnBook>> SearchByTitleLocalAsync(string title);
    void Add(IsbnBook book);
    void Detach(IsbnBook book);
}