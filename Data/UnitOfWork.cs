using Bookself.Data.Repositories;
using Bookself.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
private IMemberRepository? _memberRepository;
    private IIsbnBookRepository? _isbnBookRepository;
    private IBookCoverRepository? _bookCoverRepository;
    private IFriendRepository? _friendRepository;
    private IBookshelfRepository? _bookshelfRepository;
    private IShelfRepository? _shelfRepository;
    private IMemberBookRepository? _memberBookRepository;
    private IShelfBookRepository? _shelfBookRepository;
    private IMemberPreferencesRepository? _memberPreferencesRepository;

    public IMemberRepository MemberRepository => _memberRepository ??= new MemberRepository(context);
    public IIsbnBookRepository IsbnBookRepository => _isbnBookRepository ??= new IsbnBookRepository(context);
    public IBookCoverRepository BookCoverRepository => _bookCoverRepository ??= new BookCoverRepository(context);
    public IFriendRepository FriendRepository => _friendRepository ??= new FriendRepository(context);
    public IBookshelfRepository BookshelfRepository => _bookshelfRepository ??= new BookshelfRepository(context);
    public IShelfRepository ShelfRepository => _shelfRepository ??= new ShelfRepository(context);
    public IMemberBookRepository MemberBookRepository => _memberBookRepository ??= new MemberBookRepository(context);
    public IShelfBookRepository ShelfBookRepository => _shelfBookRepository ??= new ShelfBookRepository(context);
    public IMemberPreferencesRepository MemberPreferencesRepository => _memberPreferencesRepository ??= new MemberPreferencesRepository(context);

    public async Task<bool> Complete()
    {
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            throw new Exception("An error occured while saving changes", ex);
        }
    }

    public bool HasChanges()
    {
        return context.ChangeTracker.HasChanges();
    }
}