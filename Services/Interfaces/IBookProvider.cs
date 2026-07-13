using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookProvider
{
    Task<BookDetailsDto?> GetBookByIsbnAsync(string isbn);
}