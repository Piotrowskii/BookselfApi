using Bookself.Data;
using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Services;

public class BookService : IBookService
{
    private readonly AppDbContext _context;
    private readonly IEnumerable<IBookProvider> _bookProviders;

    public BookService(AppDbContext context, IEnumerable<IBookProvider> bookProviders)
    {
        _context = context;
        _bookProviders = bookProviders;
    }

    public async Task<BookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var cachedBook = await _context.IsbnBooks.FirstOrDefaultAsync(b => b.Isbn == isbn);
        if (cachedBook != null)
        {
            return MapToDto(cachedBook);
        }

        BookDetailsDto? searchedBook = null;

        foreach (var provider in _bookProviders)
        {
            searchedBook = await provider.GetBookByIsbnAsync(isbn);
            if (searchedBook != null)
            break;
        }

        if (searchedBook == null) return null;

        var newBook = new IsbnBook
        {
            Isbn = searchedBook.Isbn,
            Title = searchedBook.Title,
            Description = searchedBook.Description,
            Publisher = searchedBook.Publisher,
            YearPublished = searchedBook.YearPublished,
            Country = searchedBook.Country,
            CoverUrl = searchedBook.CoverUrl,
            Authors = searchedBook.Authors,
        };

        _context.IsbnBooks.Add(newBook);
        await _context.SaveChangesAsync();

        return MapToDto(newBook);
    }
    private static BookDetailsDto MapToDto(IsbnBook book)
    {
        return new BookDetailsDto
        {
            Isbn = book.Isbn,
            Title = book.Title,
            Description = book.Description,
            Publisher = book.Publisher,
            YearPublished = book.YearPublished,
            Country = book.Country,
            CoverUrl = book.CoverUrl,
            Authors = book.Authors
        };
    }
}