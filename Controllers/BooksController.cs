using Bookself.DTOs;
using Bookself.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Bookself.Controllers;

public class BooksController : BaseApiController
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpGet("search/{isbn}")]
    public async Task<ActionResult<IsbnBookDetailsDto>> SearchBookByIsbn(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn))
        {
            return BadRequest("ISBN cannot be empty.");
        }

        try
        {
        var book = await _bookService.GetBookByIsbnAsync(isbn);

        if (book == null)
        {
            return NotFound($"No book found with ISBN: {isbn}");
        }
        
        return Ok(book);
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, "There was a problem while connecting to Google Books API. Please try again later.");
        }
    }
}