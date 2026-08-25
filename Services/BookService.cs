using System.Diagnostics.Tracing;
using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Bookself.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Services;

public class BookService(IUnitOfWork unitOfWork, IEnumerable<IBookProvider> bookProviders) : IBookService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IEnumerable<IBookProvider> _bookProviders = bookProviders;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);

        if (string.IsNullOrEmpty(isbn)) return null;
        
        var cachedBook = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(isbn);
        if (cachedBook != null)
        {
            return cachedBook.ToDto();
        }

        var finalBook = await FetchBookAsync(isbn);

        if (finalBook == null) return null;
        
        finalBook.Isbn = isbn;

        if (string.IsNullOrWhiteSpace(finalBook.CoverUrl))
        {
            finalBook.CoverUrl = await FetchCoverFromFallbackAsync(isbn);
        }

        return await SaveAndCacheBookAsync(finalBook);
    }

    public async Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title)
    {
        var primaryProviders = _bookProviders
            .Where(p => !p.IsFallback)
            .ToList();

        var searchTasks = primaryProviders.Select(async provider =>
        {
            try
            {
                return await provider.SearchIsbnsByTitleAsync(title);
            }
            catch (HttpRequestException)
            {
                return Enumerable.Empty<string>();
            }
        });
        
        var searchResults = await Task.WhenAll(searchTasks);

        var uniqueIsbns = searchResults
            .SelectMany(r => r)
            .Where(isbn => !string.IsNullOrWhiteSpace(isbn))
            .Select(IsbnConverter.NormalizeAndConvertToIsbn13)
            .Distinct()
            .Take(10)
            .ToList();
        
        var fullBooks = new List<IsbnBookDetailsDto>();

        foreach (var isbn in uniqueIsbns)
        {
            var book = await GetBookByIsbnAsync(isbn);
            if (book != null)
            {
                fullBooks.Add(book);
            }
        }
        
        return fullBooks;
    }

    private async Task<IsbnBookDetailsDto?> FetchBookAsync(string isbn)
    {
        IsbnBookDetailsDto? finalBook = null;

        var primaryProviders = _bookProviders
            .Where(p => !p.IsFallback)
            .ToList();

        var fetchTasks = primaryProviders.Select(async provider =>
        {
            try
            {
                var fetchedBook = await provider.GetBookByIsbnAsync(isbn);
                return (Provider: provider, Book: fetchedBook);
            }
            catch (HttpRequestException)
            {
                return (Provider: provider, Book: (IsbnBookDetailsDto?)null);
            }
        });

        var results = await Task.WhenAll(fetchTasks);

        foreach (var result in results.OrderBy(r => r.Provider.Priority))
        {
            if (result.Book == null) continue;

            if (finalBook == null)
            {
                finalBook = InitializeBaseBook(result.Book);
            }
            else
            {
                MergeBookInfo(finalBook, result.Book, result.Provider);
            }
        }

        return finalBook;
    }

    private async Task<string?> FetchCoverFromFallbackAsync(string isbn)
    {
        var fallbackProviders = _bookProviders.Where(p => p.IsFallback);

        foreach (var fallbackProvider in fallbackProviders)
        {
            try
            {
                var fetchedBook = await fallbackProvider.GetBookByIsbnAsync(isbn);
                
                if (fetchedBook == null) continue;
                
                if (!string.IsNullOrWhiteSpace(fetchedBook.CoverUrl))
                {
                    return fetchedBook.CoverUrl;
                }
            }
            catch (HttpRequestException)
            {
                continue;
            }
        }
        return null;
    }

    private IsbnBookDetailsDto? InitializeBaseBook(IsbnBookDetailsDto fetchedBook)
    {
        return new IsbnBookDetailsDto
        {
            Isbn = fetchedBook.Isbn,
            Title = fetchedBook.Title,
            Description = fetchedBook.Description,
            Publisher = fetchedBook.Publisher,
            YearPublished = fetchedBook.YearPublished,
            Language = fetchedBook.Language,
            CoverUrl = fetchedBook.CoverUrl,
            Authors = fetchedBook.Authors ?? []
        };
    }

    private void MergeBookInfo(IsbnBookDetailsDto finalBook, IsbnBookDetailsDto fetchedBook, IBookProvider provider)
    {
        if (string.IsNullOrWhiteSpace(fetchedBook.Title) || finalBook.Title == "Unknown Title")
            finalBook.Title = fetchedBook.Title;
        
        if (string.IsNullOrWhiteSpace(finalBook.Description))
            finalBook.Description = fetchedBook.Description;
        
        if (string.IsNullOrWhiteSpace(finalBook.Publisher))
            finalBook.Publisher = fetchedBook.Publisher;
        
        finalBook.YearPublished ??= fetchedBook.YearPublished;
        
        if (string.IsNullOrWhiteSpace(finalBook.Language))
            finalBook.Language = fetchedBook.Language;

        if (finalBook.Authors == null || finalBook.Authors.Count() == 0)
            finalBook.Authors = fetchedBook.Authors ?? [];

        if (provider is EIsbnService && !string.IsNullOrWhiteSpace(fetchedBook.CoverUrl))
        {
            finalBook.CoverUrl = fetchedBook.CoverUrl;
        }
        else if (string.IsNullOrWhiteSpace(finalBook.CoverUrl))
        {
            finalBook.CoverUrl = fetchedBook.CoverUrl;
        }
    }

    private async Task<IsbnBookDetailsDto?> SaveAndCacheBookAsync(IsbnBookDetailsDto finalBook)
    {
        var newBook = new IsbnBook
        {
            Isbn = finalBook.Isbn,
            Title = finalBook.Title,
            Description = finalBook.Description,
            Publisher = finalBook.Publisher,
            YearPublished = finalBook.YearPublished,
            Language = finalBook.Language,
            CoverUrl = finalBook.CoverUrl,
            Authors = finalBook.Authors,
        };
        
        _unitOfWork.IsbnBookRepository.Add(newBook);

        try
        {
            await _unitOfWork.Complete();
        }
        catch (Exception)
        {
            _unitOfWork.IsbnBookRepository.Detach(newBook);
            var existingBook = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(finalBook.Isbn);

            if (existingBook != null)
            {
                return existingBook.ToDto();
            }
            
            return null;
        }
        
        return newBook.ToDto();
    }
}