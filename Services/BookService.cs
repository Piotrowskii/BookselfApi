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

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnLocalAsync(string isbn)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var cachedBook = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(isbn);
        return cachedBook?.ToDto();
    }

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnExternalAsync(string isbn)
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
            finalBook.CoverLastCheckedAt = DateTime.UtcNow;
        }

        return await SaveAndCacheBookAsync(finalBook);
    }

    public async Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleLocalAsync(string title)
    {
        var books = await _unitOfWork.IsbnBookRepository.SearchByTitleLocalAsync(title);
        return books.Select(b => b.ToDto());
    }

    public async Task<string?> FetchCoverAsync(string isbn)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var book = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(isbn);

        if (book == null || !string.IsNullOrWhiteSpace(book.CoverUrl))
        {
            return null;
        }

        if (book.CoverLastCheckedAt.HasValue && (DateTime.UtcNow - book.CoverLastCheckedAt.Value).TotalDays < 30)
        {
            return null;
        }
        
        var coverUrl = await FetchCoverFromFallbackAsync(isbn);
        
        book.CoverLastCheckedAt = DateTime.UtcNow;
        book.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(coverUrl))
        {
            book.CoverUrl = coverUrl;
        }

        await _unitOfWork.Complete();
        return coverUrl;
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
            Authors = fetchedBook.Authors ?? [],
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
            Subjects =  finalBook.Subjects,
            Source = finalBook.Source == Entities.Enums.BookSource.Unknown ? Entities.Enums.BookSource.OpenLibrary : finalBook.Source,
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