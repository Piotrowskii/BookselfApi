using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookself.Controllers;

[Authorize]
public class BookshelvesController (IUnitOfWork unitOfWork) : BaseApiController
{
    [HttpGet("member/{memberId}")]
    public async Task<ActionResult<IEnumerable<BookshelfNameDto>>> GetBookshelfNames(string memberId)
    {
        var bookshelves = await unitOfWork.BookshelfRepository.GetBookshelfNamesAsync(memberId);
        return Ok(bookshelves);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LibraryBookshelfDto>> GetBookshelf(Guid id, [FromQuery] string memberId)
    {
        var bookshelf = await unitOfWork.BookshelfRepository.GetBookshelfByIdAsync(id, memberId);

        if (bookshelf == null) return NotFound();

        return Ok(bookshelf.ToLibraryDto());
    }
}