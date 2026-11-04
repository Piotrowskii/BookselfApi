using Bookself.DTOs;
using Bookself.Services.Interfaces;
using Bookself.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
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

    [EnableRateLimiting("GuestRateLimit")]
    [HttpGet("local/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> SearchLocalByIsbn(string isbn, [FromQuery] BookSourceLanguage? language)
    {
        if (string.IsNullOrWhiteSpace(isbn)) return BadRequest("ISBN cannot be empty.");

        var book = await _bookService.GetLocalBookByIsbnAsync(isbn, language);
        if (book == null) return NotFound($"No local book found with ISBN: {isbn}");
        
        return Ok(book);
    }
    
    /// <summary>
    /// Searches for a book by its ISBN.
    /// </summary>
    /// <param name="isbn">The ISBN string of the book to retrieve.</param>
    /// <remarks>
    /// Searches for the book using the given International Standard Book Number (ISBN).
    /// When successful returns a IsbnBookDetailsDto object with detailed information about the found book.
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
    [HttpGet("external/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> SearchExternalByIsbn(string isbn, [FromQuery] BookSourceLanguage? language)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return BadRequest("ISBN cannot be empty.");
        }
        
        var book = await _bookService.GetExternalBookByIsbnAsync(isbn, language);

        if (book == null)
        {
            return NotFound($"No book found with ISBN: {isbn}");
        }
        
        return Ok(book);
    }

    /// <summary>
    /// Searches for a book by given title.
    /// </summary>
    /// <param name="title">A string with a query which will be sent to third party APIs to retrieve matching books.</param>
    /// <remarks>
    /// THIS SUMMARY IS OUTDATED!!
    /// Sends a request to Polish National Library and Open Library APIs with the given title and gets back a list of ISBNs.
    /// It then goes one by one through said list, sending an ISBN search request to all provider APIs to get detailed information about each book.
    /// Information from multiple providers for the same ISBN is merged into a single result.
    /// When successful, returns a list of IsbnBookDetailsDto objects with detailed information about the found books; the list may be empty if no matches were found.
    /// Guest users have a rate limit on how many requests they can send.
    /// </remarks>
    /// <returns>
    /// <list type="bullet">
    /// <item><b>200 Ok</b> - when the search is successful (may return an empty list)</item>
    /// <item><b>400 Bad Request</b> - if the provided title is null, empty, or consists only of whitespace.</item>
    /// <item><b>429 Too Many Requests</b> - if a guest user sends too many requests.</item>
    /// </list>
    /// </returns>
    [EnableRateLimiting("HeavySearchRateLimit")]
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<IsbnBookDetailsDto>>> SearchByTitle([FromQuery] string title, [FromQuery] BookSourceLanguage? language)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest("Title cannot be empty.");
        }
        var books = await _bookService.SearchBooksByTitleAsync(title, language);
        return Ok(books);
    }

    [EnableRateLimiting("HeavySearchRateLimit")]
    [HttpGet("search/author")]
    public async Task<ActionResult<IEnumerable<IsbnBookDetailsDto>>> SearchByAuthor([FromQuery] string author,
        [FromQuery] BookSourceLanguage? language)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return BadRequest("Author cannot be empty.");
        }
        
        var books = await _bookService.SearchBooksByAuthorAsync(author, language);
        return Ok(books);
    }

    [EnableRateLimiting("GuestRateLimit")]
    [HttpPost("update/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> UpdateByIsbn(string isbn,
        [FromQuery] BookSourceLanguage? language, [FromQuery] DateTime? updatedAt)
    {
        if (string.IsNullOrWhiteSpace(isbn)) return BadRequest("ISBN cannot be empty.");

        DateTime? clientUpdatedAt = updatedAt switch
        {
            null => null,
            { Kind: DateTimeKind.Unspecified } d => DateTime.SpecifyKind(d, DateTimeKind.Utc),
            var d => d.Value.ToUniversalTime()
        };
        
        var book = await _bookService.UpdateBookAsync(isbn, language, clientUpdatedAt);
        if (book == null) return NoContent();
        
        return Ok(book);
    }
}