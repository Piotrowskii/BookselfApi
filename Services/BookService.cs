using System.Diagnostics.Tracing;
using Bookself.Data;
using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Services;

public class BookService(IUnitOfWork unitOfWork, IEnumerable<IBookProvider> bookProviders) : IBookService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IEnumerable<IBookProvider> _bookProviders = bookProviders;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var cachedBook = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(isbn);
        if (cachedBook != null)
        {
            return cachedBook.ToDto();
        }

        IsbnBookDetailsDto? finalBook = null;
        
        var primaryProviders = _bookProviders.Where(p => !p.IsFallback);
        var fallbackProviders = _bookProviders.Where(p => p.IsFallback);

        foreach (var provider in primaryProviders)
        {
            try
            {
                if (await provider.GetBookByIsbnAsync(isbn) is not IsbnBookDetailsDto fetchedBook) continue;
            
                if (finalBook == null)
                {
                    finalBook = new IsbnBookDetailsDto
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
                // Fill missing book info
                else
                {
                    if (string.IsNullOrWhiteSpace(finalBook.Title) || finalBook.Title == "Unknown Title")
                        finalBook.Title = fetchedBook.Title;
                    if (string.IsNullOrWhiteSpace(finalBook.Description))
                        finalBook.Description = fetchedBook.Description;
                    if (string.IsNullOrWhiteSpace(finalBook.Publisher))
                        finalBook.Publisher = fetchedBook.Publisher;
                    finalBook.YearPublished ??= fetchedBook.YearPublished;
                    if (string.IsNullOrWhiteSpace(finalBook.Language))
                        finalBook.Language = fetchedBook.Language;
                    if (finalBook.Authors == null || finalBook.Authors.Count == 0)
                        finalBook.Authors = fetchedBook.Authors ?? [];
                    // Prioritize covers from e-isbn since they are better quality
                    if (provider is EIsbnService && !string.IsNullOrWhiteSpace(fetchedBook.CoverUrl))
                    {
                        finalBook.CoverUrl = fetchedBook.CoverUrl;
                    }
                    else if (string.IsNullOrWhiteSpace(finalBook.CoverUrl))
                    {
                        finalBook.CoverUrl = fetchedBook.CoverUrl;
                    }
                }
            }
            catch (HttpRequestException)
            {
                // If the currently requested provider is unavailable/returns an error just continue with the next one
                // Without this try-catch block program would stop if Google Books API returned an error (which happens quite often) and would never send request to e-isbn
                continue;
            }
        }

        if (finalBook == null)
        {
            foreach (var fallbackProvider in fallbackProviders)
            {
                try
                {
                    if (await fallbackProvider.GetBookByIsbnAsync(isbn) is not IsbnBookDetailsDto fetchedBook) continue;

                    finalBook = new IsbnBookDetailsDto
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
                    
                    if(finalBook != null) break;
                }
                catch (HttpRequestException)
                {
                    continue;
                }
            }
        }

        if (finalBook == null) return null;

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
            // Detach the newBook entity to avoid tracking issues (e.g. if two clients try to add the same book at the same time)
            _unitOfWork.IsbnBookRepository.Detach(newBook);

            var existingBook = await _unitOfWork.IsbnBookRepository.GetByIsbnAsync(isbn);
            if (existingBook != null)
            {
                return existingBook.ToDto();
            }
            else
            {
                return null;
            }
        }

        return newBook.ToDto();
    }
}