using Bookself.Data.Repositories;
using Bookself.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Bookself.Data;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
private IMemberRepository? _memberRepository;
    private IIsbnBookRepository? _isbnBookRepository;
    private IFriendRepository? _friendRepository;
    private IBookshelfRepository? _bookshelfRepository;
    private IShelfRepository? _shelfRepository;
    private IMemberBookRepository? _memberBookRepository;
    private IShelfBookRepository? _shelfBookRepository;
    private IMemberPreferencesRepository? _memberPreferencesRepository;
    private IAchievementRepository? _achievementRepository;

    public IMemberRepository MemberRepository => _memberRepository ??= new MemberRepository(context);
    public IIsbnBookRepository IsbnBookRepository => _isbnBookRepository ??= new IsbnBookRepository(context);
    public IFriendRepository FriendRepository => _friendRepository ??= new FriendRepository(context);
    public IBookshelfRepository BookshelfRepository => _bookshelfRepository ??= new BookshelfRepository(context);
    public IShelfRepository ShelfRepository => _shelfRepository ??= new ShelfRepository(context);
    public IMemberBookRepository MemberBookRepository => _memberBookRepository ??= new MemberBookRepository(context);
    public IShelfBookRepository ShelfBookRepository => _shelfBookRepository ??= new ShelfBookRepository(context);
    public IMemberPreferencesRepository MemberPreferencesRepository => _memberPreferencesRepository ??= new MemberPreferencesRepository(context);
    public IAchievementRepository AchievementRepository => _achievementRepository ??= new AchievementRepository(context);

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

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await context.Database.BeginTransactionAsync();
    }
}