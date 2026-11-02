using Bookself.DTOs;
using Bookself.Entities.Enums;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<IsbnBookDetailsDto?> GetLocalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null);
    Task<IsbnBookDetailsDto?> GetExternalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null);
    Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title, BookSourceLanguage? preferredLanguage = null);
    Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByAuthorAsync(string author, BookSourceLanguage? preferredLanguage = null);
    Task<Dictionary<string, IsbnBookDetailsDto>> GetMergedBooksByIsbnAsync(IEnumerable<string> isbns, BookSourceLanguage? preferredLanguage = null);
    Task<IsbnBookDetailsDto?> UpdateBookAsync(string isbn, BookSourceLanguage? preferredLanguage = null, DateTime? clientUpdatedAt = null);
}