using Bookself.DTOs;
using Bookself.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Bookself.Controllers;

public class BooksController : BaseApiController
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    /// <summary>
    /// Searches for a book by its ISBN.
    /// </summary>
    /// <param name="isbn">The ISBN string of the book to retrieve.</param>
    /// <remarks>
    /// Searches for the book using the given International Standard Book Number (ISBN).
    /// When successfull returns a IsbnBookDetailsDto object with detailed information about the found book.
    /// Guest users have a rate limit on how many requests they can send.
    /// </remarks>
    /// <returns>
    /// <list type="bullet">
    /// <item><b>200 Ok</b> - when a book is found</item>
    /// <item><b>400 Bad Request</b> - if the provided ISBN is null, empty, or consists only of whitespace.</item>
    /// <item><b>404 Not Found</b> - if no book could be found with the specified ISBN.</item>
    /// <item><b>429 Too Many Requests</b> - if a guest user sends too many requests.</item>
    /// </list>
    /// </returns> 
    [EnableRateLimiting("GuestRateLimit")]
    [HttpGet("search/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> SearchBookByIsbn(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn) || isbn.Length > 20)
        {
            return BadRequest("ISBN cannot be empty or is too long.");
        }
        
        var book = await _bookService.GetBookByIsbnAsync(isbn);

        if (book == null)
        {
            return NotFound($"No book found with ISBN: {isbn}");
        }
        
        return Ok(book);
    }
}