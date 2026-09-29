using Bookself.DTOs;
using Bookself.Entities.Enums;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<IsbnBookDetailsDto?> GetLocalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null);
    Task<IsbnBookDetailsDto?> GetExternalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null);
    Task<string?> FindMissingCoverAsync(string isbn, BookSourceLanguage? preferredLanguage = null);
    Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title);
}