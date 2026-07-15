using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn);
}