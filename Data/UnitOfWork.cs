using Bookself.Data.Repositories;
using Bookself.Data.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private IMemberRepository? _memberRepository;
    private IBookRepository? _bookRepository;
    private ISyncRepository? _syncRepository;
    private IFriendRepository? _friendRepository;

    public IMemberRepository MemberRepository => _memberRepository ?? new MemberRepository(context);
        public IBookRepository BookRepository => _bookRepository ?? new BookRepository(context);
    public ISyncRepository SyncRepository => _syncRepository ?? new SyncRepository(context);
    public IFriendRepository FriendRepository => _friendRepository ?? new FriendRepository(context);

    public async Task<bool> Complete()
    {
        try
        {
            return await context.SaveChangesAsync() > 0;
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