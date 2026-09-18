using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<IsbnBookDetailsDto?> GetBookByIsbnLocalAsync(string isbn);
    Task<IsbnBookDetailsDto?> GetBookByIsbnExternalAsync(string isbn);
    Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleLocalAsync(string title);
    Task<string?> FetchCoverAsync(string isbn);
}