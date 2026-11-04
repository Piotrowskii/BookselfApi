using Bookself.Entities;
using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class SyncRequestDto
{
    public long LastRowVersion { get; set; }
    public SyncPayloadDto Changes { get; set; } = new();
    public BookSourceLanguage? PreferredLanguage { get; set; }
}

public class SyncResponseDto
{
    public long NewRowVersion { get; set; }
    public SyncPayloadDto Updates { get; set; } = new();
}

public class SyncPayloadDto
{
    public List<MemberBookSyncDto> MemberBooks { get; set; } = [];
    public List<BookshelfSyncDto> Bookshelves { get; set; } = [];
    public List<ShelfSyncDto> Shelves { get; set; } = [];
    public List<ShelfBookSyncDto> ShelfBooks { get; set; } = [];
}

public abstract class SyncEntityDto
{
    public Guid Id { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class MemberBookSyncDto : SyncEntityDto
{
    public required FavouriteStatus FavouriteStatus { get; set; }
    public string Title { get; set; } = null!;
    public List<string> Authors { get; set; } = [];
    public MemberBookStatus BookStatus { get; set; }
    public DateTime AddedAt { get; set; }
    public int NumberOfCopies { get; set; } = 1;
    public string? Isbn { get; set; }
    public string MemberId { get; set; } = null!;
    public IsbnBookDetailsDto? IsbnBook { get; set; }
}

public class BookshelfSyncDto : SyncEntityDto
{
    public string Name { get; set; } = null!;
    public required int Order { get; set; }
    public required int BookWidth { get; set; }
    public string MemberId { get; set; } = null!;
}

public class ShelfSyncDto : SyncEntityDto
{
    public int Order { get; set; }
    public Guid BookshelfId { get; set; }
}

public class ShelfBookSyncDto : SyncEntityDto
{
    public int Order { get; set; }
    public Guid MemberBookId { get; set; }
    public Guid ShelfId { get; set; }
}

public class SyncCheckResponseDto
{
    public bool HasUpdates { get; set; }
}