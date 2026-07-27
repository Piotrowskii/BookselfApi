namespace Bookself.Data.Repositories.Interfaces;

public interface IUnitOfWork
{
    IMemberRepository MemberRepository { get; }
    IBookRepository BookRepository { get; }
    ISyncRepository SyncRepository { get; }
    IFriendRepository FriendRepository { get; }

    Task<bool> Complete();
    bool HasChanges();
}