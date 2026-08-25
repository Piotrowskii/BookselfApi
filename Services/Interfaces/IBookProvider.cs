using Bookself.DTOs;

namespace Bookself.Services.Interfaces;

public interface IBookProvider
{
    bool IsFallback { get; }
    public int Priority { get; }
    Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn);
    Task<IEnumerable<string>> SearchIsbnsByTitleAsync(string title)
        => Task.FromResult(Enumerable.Empty<string>());
}