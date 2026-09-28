namespace Bookself.Data.Repositories.Interfaces;

public interface IUnitOfWork
{
    IMemberRepository MemberRepository { get; }
    IIsbnBookRepository IsbnBookRepository { get; }
    IBookCoverRepository BookCoverRepository { get; }
    IFriendRepository FriendRepository { get; }
    IBookshelfRepository BookshelfRepository { get; }
    IShelfRepository ShelfRepository { get; }
    IMemberBookRepository MemberBookRepository { get; }
    IShelfBookRepository ShelfBookRepository { get; }
    IMemberPreferencesRepository MemberPreferencesRepository { get; }

    Task<bool> Complete();
    bool HasChanges();
}