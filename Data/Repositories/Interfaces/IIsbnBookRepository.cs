using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IIsbnBookRepository
{
    Task<IsbnBook?> GetByIsbnAsync(string isbn);
    void Add(IsbnBook book);
    void Detach(IsbnBook book);
}