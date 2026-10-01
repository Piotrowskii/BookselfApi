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

    public async Task<Dictionary<string, IsbnBookDetailsDto>> GetMergedBooksByIsbnAsync(IEnumerable<string> isbns, BookSourceLanguage? preferredLanguage = null)
    {
        var variants = await unitOfWork.IsbnBookRepository.GetVariantsByIsbnAsync(isbns);

        return variants
            .GroupBy(v => v.Isbn)
            .ToDictionary(g => g.Key, g => IsbnBookMerger.Merge(g, preferredLanguage)!);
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