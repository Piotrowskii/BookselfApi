using System.Diagnostics.Tracing;
using Bookself.Data;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Services;

public class BookService(AppDbContext context, IEnumerable<IBookProvider> bookProviders) : IBookService
{
    private readonly AppDbContext _context = context;
    private readonly IEnumerable<IBookProvider> _bookProviders = bookProviders;

    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var cachedBook = await _context.IsbnBooks.FirstOrDefaultAsync(b => b.Isbn == isbn);
        if (cachedBook != null)
        {
            return cachedBook.ToDto();
        }

        IsbnBookDetailsDto? finalBook = null;

        foreach (var provider in _bookProviders)
        {
            try
            {
                var fetchedBook = await provider.GetBookByIsbnAsync(isbn);

                if (fetchedBook != null)
                {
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
            }
            catch (HttpRequestException)
            {
                // If the currently requested provider is unavaible/returns an error just continue with the next one
                // Without this try-catch block program would stop if Google Books API returned an error (which happens quite often) and would never send request to e-isbn
                continue;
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

        _context.IsbnBooks.Add(newBook);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Detach the newBook entity to avoid tracking issues (e.g. if two clients try to add the same book at the same time)
            _context.Entry(newBook).State = EntityState.Detached;

            var existingBook = await _context.IsbnBooks.FirstOrDefaultAsync(b => b.Isbn == isbn);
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