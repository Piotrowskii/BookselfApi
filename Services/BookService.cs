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

        IsbnBookDetailsDto? searchedBook = null;

        foreach (var provider in _bookProviders)
        {
            try
            {
                searchedBook = await provider.GetBookByIsbnAsync(isbn);
                if (searchedBook != null) break;
            }
            catch (HttpRequestException)
            {
                // If the currently requested provider is unavaible/returns an error just continue with the next one
                // Without this try-catch block program would stop if Google Books API returned an error (which happens quite often) and would never send request to e-isbn
                continue;
            }
        }

        if (searchedBook == null) return null;

        var newBook = new IsbnBook
        {
            Isbn = searchedBook.Isbn,
            Title = searchedBook.Title,
            Description = searchedBook.Description,
            Publisher = searchedBook.Publisher,
            YearPublished = searchedBook.YearPublished,
            Language = searchedBook.Language,
            CoverUrl = searchedBook.CoverUrl,
            Authors = searchedBook.Authors,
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