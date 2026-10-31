using Bookself.Data.Repositories.Interfaces;
using Bookself.DTOs;
using Bookself.Entities.Enums;
using Bookself.Extensions;
using Bookself.Services.Interfaces;
using Bookself.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookself.Controllers;

[Authorize]
public class BookshelvesController (IUnitOfWork unitOfWork, IBookService bookService) : BaseApiController
{
    [HttpGet("member/{memberId}")]
    public async Task<ActionResult<IEnumerable<BookshelfNameDto>>> GetBookshelfNames(string memberId)
    {
        var targetMember = await unitOfWork.MemberRepository.GetMemberByIdAsync(memberId);
        if (targetMember == null) return NotFound();
        
        var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(memberId);
        if (!MemberAccess.CanView(User.GetMemberId(), memberId, prefs, AccessScope.Library))
            return Forbid();
        
        var bookshelves = await unitOfWork.BookshelfRepository.GetBookshelfNamesAsync(memberId);
        return Ok(bookshelves);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LibraryBookshelfDto>> GetBookshelf(Guid id, [FromQuery] string memberId, [FromQuery] BookSourceLanguage? language)
    {
        var prefs = await unitOfWork.MemberPreferencesRepository.GetByMemberIdAsync(memberId);
        if (!MemberAccess.CanView(User.GetMemberId(), memberId, prefs, AccessScope.Library))
            return Forbid();
        
        var bookshelf = await unitOfWork.BookshelfRepository.GetBookshelfByIdAsync(id, memberId);

        if (bookshelf == null) return NotFound();
        
        var books = await bookService.GetMergedBooksByIsbnAsync(new[] { bookshelf }.GetIsbns(), language);

        return Ok(bookshelf.ToLibraryDto(books));
    }
}