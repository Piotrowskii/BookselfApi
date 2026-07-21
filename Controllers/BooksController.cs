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

    [EnableRateLimiting("GuestRateLimit")]
    [HttpGet("search/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> SearchBookByIsbn(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return BadRequest("ISBN cannot be empty.");
        }
        
        var book = await _bookService.GetBookByIsbnAsync(isbn);

        if (book == null)
        {
            return NotFound($"No book found with ISBN: {isbn}");
        }
        
        return Ok(book);
    }
}