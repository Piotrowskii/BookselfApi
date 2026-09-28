using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<IsbnBookDetailsDto?> GetLocalBookByIsbnAsync(string isbn);
    Task<IsbnBookDetailsDto?> GetExternalBookByIsbnAsync(string isbn);
    Task<string?> FindMissingCoverAsync(string isbn);
    Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title);
}