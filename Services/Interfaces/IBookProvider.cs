using Bookself.DTOs;
using Bookself.Entities.Enums;

namespace Bookself.Services.Interfaces;

public interface IBookProvider
{
    bool IsFallback { get; }
    public int Priority { get; }
    public BookSource Source { get; }
    Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn);
    Task<IEnumerable<string>> SearchIsbnsByTitleAsync(string title)
        => Task.FromResult(Enumerable.Empty<string>());
}