using System.Diagnostics.Tracing;
using System.Runtime.InteropServices.JavaScript;
using System.Xml;
using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Bookself.Helpers;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace Bookself.Services;

public class BookService(IUnitOfWork unitOfWork, IEnumerable<IBookProvider> bookProviders) : IBookService
{
    public async Task<IsbnBookDetailsDto?> GetLocalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);

        if (string.IsNullOrEmpty(isbn)) return null;
        
        var variants = await unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);

        return IsbnBookMerger.Merge(variants, preferredLanguage);
    }

    public async Task<IsbnBookDetailsDto?> GetExternalBookByIsbnAsync(string isbn, BookSourceLanguage? preferredLanguage = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var variants = await unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);

        foreach (var group in Enum.GetValues<BookSourceLanguage>())
        {
            var stored = variants.Select(v => v.Source).ToHashSet();

            var primaryProviders = bookProviders
                .Where(p => !p.IsFallback && p.Source.GetLanguage() == group && !stored.Contains(p.Source))
                .ToList();

            foreach (var (source, dto) in await FetchFromProvidersAsync(primaryProviders, isbn))
            {
                var saved = await SaveVariantAsync(isbn, source, dto);
                if (saved != null) variants.Add(saved);
            }

            var groupVariants = variants.Where(v => v.Source.GetLanguage() == group).ToList();
            var needsFallback = groupVariants.Count == 0 ||
                                groupVariants.All(v => string.IsNullOrWhiteSpace(v.CoverUrl));
            if (!needsFallback) continue;
            
            stored = variants.Select(v => v.Source).ToHashSet();
            var fallbackProviders = bookProviders
                .Where(p => p.IsFallback && p.Source.GetLanguage() == group && !stored.Contains(p.Source))
                .ToList();

            foreach (var (source, dto) in await FetchFromProvidersAsync(fallbackProviders, isbn))
            {
                var saved = await SaveVariantAsync(isbn, source, dto);
                if (saved != null) variants.Add(saved);
            }
        }
        
        return IsbnBookMerger.Merge(variants, preferredLanguage);
    }

    public async Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByTitleAsync(string title, BookSourceLanguage? preferredLanguage = null)
    {
        var variants = await unitOfWork.IsbnBookRepository.SearchByTitleAsync(title);

        return variants
            .GroupBy(v => v.Isbn)
            .Select(g => IsbnBookMerger.Merge(g, preferredLanguage))
            .OfType<IsbnBookDetailsDto>()
            .OrderBy(b => b.Title)
            .ToList();
    }

    public async Task<IEnumerable<IsbnBookDetailsDto>> SearchBooksByAuthorAsync(string author,
        BookSourceLanguage? preferredLanguage = null)
    {
        var variants = await unitOfWork.IsbnBookRepository.SearchByAuthorAsync(author);

        return variants
            .GroupBy(v => v.Isbn)
            .Select(g => IsbnBookMerger.Merge(g, preferredLanguage))
            .OfType<IsbnBookDetailsDto>()
            .OrderBy(b => b.Title)
            .ToList();
    }

    public async Task<Dictionary<string, IsbnBookDetailsDto>> GetMergedBooksByIsbnAsync(IEnumerable<string> isbns, BookSourceLanguage? preferredLanguage = null)
    {
        var variants = await unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbns);

        return variants
            .GroupBy(v => v.Isbn)
            .Select(g => IsbnBookMerger.Merge(g, preferredLanguage))
            .OfType<IsbnBookDetailsDto>()
            .ToDictionary(b => b.Isbn);
    }
    
    private static async Task<List<(BookSource Source, IsbnBookDetailsDto Dto)>> FetchFromProvidersAsync(
        IEnumerable<IBookProvider> providers, string isbn)
    {
        var tasks = providers.Select(async provider =>
        {
            try
            {
                return (provider.Source, Book: await provider.GetBookByIsbnAsync(isbn));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or XmlException
                                           or TaskCanceledException)
            {
                return (provider.Source, Book: (IsbnBookDetailsDto?)null);
            }
        });
        
        var results = await Task.WhenAll(tasks);

        return results
            .Where(r => r.Book != null)
            .Select(r => (r.Source, r.Book!))
            .ToList();
    }

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromDays(7);
    public async Task<IsbnBookDetailsDto?> UpdateBookAsync(string isbn, BookSourceLanguage? preferredLanguage = null, DateTime? clientUpdatedAt = null)
    {
        isbn = IsbnConverter.NormalizeAndConvertToIsbn13(isbn);
        if (string.IsNullOrEmpty(isbn)) return null;
        
        var variants = await unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbn);
        if (variants.Count == 0) return null;

        if (clientUpdatedAt != null)
        {
            var local = IsbnBookMerger.Merge(variants, preferredLanguage);
            if (local != null && local.UpdatedAt.TruncateToMilliseconds() > clientUpdatedAt.Value) return local;
        }
        
        var threshold = DateTime.UtcNow - UpdateInterval;

        var due = variants.Where(v => v.LastCheckedAt <= threshold).ToList();
        if (due.Count == 0) return null;
        
        var dueSources = due.Select(v => v.Source).ToHashSet();
        var providers = bookProviders.Where(p => dueSources.Contains(p.Source)).ToList();
        
        var now = DateTime.UtcNow;
        var changed = false;

        foreach (var (source, dto) in await FetchFromProvidersAsync(providers, isbn))
        {
            var variant = due.First(v => v.Source == source);

            if (ApplyChanges(variant, dto))
            {
                variant.UpdatedAt = now;
                changed = true;
            }
            
            variant.LastCheckedAt = now;
        }
        
        if (unitOfWork.HasChanges()) await unitOfWork.Complete();
        
        return changed ? IsbnBookMerger.Merge(variants, preferredLanguage) : null;
    }

    private static bool ApplyChanges(IsbnBook book, IsbnBookDetailsDto dto)
    {
        var changed = false;

        if (!string.IsNullOrWhiteSpace(dto.Title) && dto.Title != "Unknown Title" && dto.Title != book.Title)
        {
            book.Title = dto.Title; 
            changed = true;
        }
        
        if (!string.IsNullOrWhiteSpace(dto.Description) && dto.Description != book.Description)
        {
            book.Description = dto.Description;
            changed = true;
        }
        
        if (!string.IsNullOrWhiteSpace(dto.Publisher) && dto.Publisher != book.Publisher)
        {
            book.Publisher = dto.Publisher;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(dto.Language) && dto.Language != book.Language)
        {
            book.Language = dto.Language;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(dto.CoverUrl) && dto.CoverUrl != book.CoverUrl)
        {
            book.CoverUrl = dto.CoverUrl;
            changed = true;
        }

        if (dto.YearPublished != null && dto.YearPublished != book.YearPublished)
        {
            book.YearPublished = dto.YearPublished;
            changed = true;
        }

        if (dto.Authors.Count > 0 && !dto.Authors.SequenceEqual(book.Authors))
        {
            book.Authors = [..dto.Authors];
            changed = true;
        }
        
        return changed;
    }

    private async Task<IsbnBook?> SaveVariantAsync(string isbn, BookSource source, IsbnBookDetailsDto dto)
    {
        var book = new IsbnBook
        {
            Isbn = isbn,
            Source = source,
            Title = dto.Title,
            Description = dto.Description,
            Publisher = dto.Publisher,
            YearPublished = dto.YearPublished,
            Language = dto.Language,
            CoverUrl = dto.CoverUrl,
            Authors = dto.Authors ?? []
        };
        
        unitOfWork.IsbnBookRepository.Add(book);

        try
        {
            await unitOfWork.Complete();
            return book;
        }
        catch (Exception)
        {
            unitOfWork.IsbnBookRepository.Detach(book);
            return await unitOfWork.IsbnBookRepository.GetVariantAsync(isbn, source);
        }
    }
}