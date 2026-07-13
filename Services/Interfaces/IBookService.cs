using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookService
{
    Task<BookDetailsDto?> GetBookByIsbnAsync(string isbn);
}