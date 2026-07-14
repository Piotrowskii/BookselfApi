using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookProvider
{
    Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn);
}