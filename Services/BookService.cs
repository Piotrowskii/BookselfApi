using System.Diagnostics.Tracing;
using System.Runtime.InteropServices.JavaScript;
using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Bookself.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Services;

public class BookService(IUnitOfWork unitOfWork, IEnumerable<IBookProvider> bookProviders) : IBookService
{
    private static readonly TimeSpan CoverRecheckInterval = TimeSpan.FromDays(30);
    
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IEnumerable<IBookProvider> _bookProviders = bookProviders;

    public async Task<IsbnBookDetailsDto?> GetLocalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);

        if (string.IsNullOrEmpty(isbn)) return null;
        
        var variants = await _unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);

        return PickPreferredVariant(variants, preferredLanguage)?.ToDto();
    }

    public async Task<IsbnBookDetailsDto?> GetExternalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var existingVariants = await _unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);
        var existingGroups = existingVariants.Select(v => v.GetLanguageGroup()).ToHashSet();

        var missingGroups = Enum.GetValues<BookSourceLanguage>()
            .Where(group => !existingGroups.Contains(group));

        var newVariants = new List<IsbnBook>();
        foreach (var group in missingGroups)
        {
            var (groupBook, covers, sources) = await FetchBookForLanguageGroupAsync(isbn, group);
            if (groupBook == null || sources.Count == 0) continue;

            groupBook.Isbn = isbn;

            var saved = await SaveAndCacheBookAsync(groupBook, sources, covers);
            if (saved != null) newVariants.Add(saved);
        }
        
        var allVariants = existingVariants.Concat(newVariants).ToList();
        return PickPreferredVariant(allVariants, preferredLanguage)?.ToDto();
    }

    public async Task<string?> FindMissingCoverAsync(string isbn, BookSourceLanguage? preferredLanguage = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var variants = await _unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);
        var book = PickPreferredVariant(variants, preferredLanguage);
        if (book == null) return null;

        var existingCover = book.GetBestCoverUrl();
        if (!string.IsNullOrWhiteSpace(existingCover)) return existingCover;

        if (book.CoverLastCheckedAt != null && DateTime.UtcNow - book.CoverLastCheckedAt.Value < CoverRecheckInterval)
        {
            return null;
        }
        
        book.CoverLastCheckedAt = DateTime.UtcNow;

        var group = book.GetLanguageGroup();

        var coverProviders = _bookProviders
            .Where(p => p.Source.GetLanguage() == group)
            .OrderBy(p => p.IsFallback ? 1 : 0)
            .ThenBy(p => p.Priority);

        (string Url, BookSource Source)? found = null;

        foreach (var provider in coverProviders)
        {
            try
            {
                var fetchedBook = await provider.GetBookByIsbnAsync(isbn);
                if (fetchedBook != null && !string.IsNullOrWhiteSpace(fetchedBook.CoverUrl))
                {
                    found = (fetchedBook.CoverUrl, provider.Source);
                    break;
                }
            }
            catch (HttpRequestException)
            {
                // try the next provider in this group
            }
        }

        if (found != null)
        {
            _unitOfWork.BookCoverRepository.Add(new BookCover
            {
                Isbn = isbn,
                Url = found.Value.Url,
                Source = found.Value.Source,
                IsbnBookId = book.Id
            });
        }

        await _unitOfWork.Complete();

        return found?.Url;
    }

    public async Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title)
    {
        var books = await _unitOfWork.IsbnBookRepository.SearchByTitleAsync(title);
        return books.Select(b => b.ToDto());
    }

    private async Task<(IsbnBookDetailsDto? Book, List<BookCover> Covers, List<BookSource> Sources)>
        FetchBookForLanguageGroupAsync(string isbn, BookSourceLanguage group)
    {
        IsbnBookDetailsDto? finalBook = null;
        var sources = new List<BookSource>();
        var covers = new List<BookCover>();

        var primaryProviders = _bookProviders
            .Where(p => !p.IsFallback && p.Source.GetLanguage() == group)
            .ToList();
        var fetchTasks = primaryProviders.Select(async provider =>
        {
            try
            {
                var fetchedBook = await provider.GetBookByIsbnAsync(isbn);
                return (Provider: provider, Book: (IsbnBookDetailsDto?)null);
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
            
            sources.Add(result.Provider.Source);
            CollectCover(covers, isbn, result.Book, result.Provider.Source);

            if (finalBook == null)
            {
                finalBook = InitializeBaseBook(result.Book);
            }
            else
            {
                MergeBookInfo(result.Book, finalBook);
            }
        }

        var hasCover = covers.Count > 0;

        if (finalBook == null || !hasCover)
        {
            var fallBackProviders = _bookProviders.Where(p => p.IsFallback && p.Source.GetLanguage() == group);

            foreach (var fallbackProvider in fallBackProviders)
            {
                try
                {
                    var fetchedBook = await fallbackProvider.GetBookByIsbnAsync(isbn);
                    if (fetchedBook == null) continue;
                    
                    sources.Add(fallbackProvider.Source);
                    CollectCover(covers, isbn, fetchedBook, fallbackProvider.Source);

                    if (finalBook == null)
                    {
                        finalBook = InitializeBaseBook(fetchedBook);
                    }
                    else
                    {
                        MergeBookInfo(finalBook, fetchedBook);
                    }
                }
                catch (HttpRequestException)
                {
                    // try the next fallback provider in this group
                }
            }
        }

        return (finalBook, covers, sources);
    }

    private static void CollectCover(List<BookCover> covers, string isbn, IsbnBookDetailsDto book, BookSource source)
    {
        if (!string.IsNullOrWhiteSpace(book.CoverUrl))
        {
            covers.Add(new BookCover { Isbn = isbn, Url = book.CoverUrl, Source = source, IsbnBookId = Guid.Empty });
        }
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
            Authors = fetchedBook.Authors ?? []
        };
    }

    private void MergeBookInfo(IsbnBookDetailsDto finalBook, IsbnBookDetailsDto fetchedBook)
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
    }

    private async Task<IsbnBookDetailsDto?> SaveAndCacheBookAsync(IsbnBookDetailsDto finalBook, List<BookSource> sources, List<BookCover> covers)
    {
        var newBook = new IsbnBook
        {
            Isbn = finalBook.Isbn,
            Title = finalBook.Title,
            Description = finalBook.Description,
            Publisher = finalBook.Publisher,
            YearPublished = finalBook.YearPublished,
            Language = finalBook.Language,
            Authors = finalBook.Authors,
            Sources = sources
        };

        foreach (var cover in covers)
        {
            cover.IsbnBookId = newBook.Id;
        }
        
        _unitOfWork.IsbnBookRepository.Add(newBook);

        foreach (var cover in covers)
        {
            _unitOfWork.BookCoverRepository.Add(cover);
        }

        try
        {
            await _unitOfWork.Complete();
        }
        catch (Exception)
        {
            _unitOfWork.IsbnBookRepository.Detach(newBook);
            var variants = await _unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(finalBook.Isbn);
            var group = sources[0].GetLanguage();
            return variants.FirstOrDefault(v => v.GetLanguageGroup() == group);
        }

        newBook.Covers = covers;
        return newBook.ToDto();
    }

    private static IsbnBook? PickPreferredVariant(List<IsbnBook> variants, BookSourceLanguage? preferredLanguage)
    {
        if (variants.Count == 0) return null;

        if (preferredLanguage != null)
        {
            var match = variants.FirstOrDefault(v => v.GetLanguageGroup() == preferredLanguage);
            if (match != null) return match;
        }

        return variants.FirstOrDefault(v => v.GetLanguageGroup() == BookSourceLanguage.English)
               ?? variants.First();
    }
}