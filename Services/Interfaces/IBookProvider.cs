using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookProvider
{
    bool IsFallback { get; }
    Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn);
}