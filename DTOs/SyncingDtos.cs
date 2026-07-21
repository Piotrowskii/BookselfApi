using Bookself.Entities;

namespace Bookself.DTOs;

public class SyncRequestDto
{
    public long LastRowVersion { get; set; }
    public SyncPayloadDto Changes { get; set; } = new();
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
    public bool IsDeleted { get; set; }
    public long RowVersion { get; set; }
}

public class MemberBookSyncDto : SyncEntityDto
{
    public bool IsFavourite { get; set; }
    public string Title { get; set; } = null!;
    public List<string> Authors { get; set; } = [];
    public MemberBookStatus BookStatus { get; set; }
    public DateTime AddedAt { get; set; }
    public string? Isbn { get; set; }
    public string MemberId { get; set; } = null!;
    public Guid? ShelfBookId { get; set; }
    public IsbnBookDetailsDto? IsbnBook { get; set; }
}

public class BookshelfSyncDto : SyncEntityDto
{
    public string Name { get; set; } = null!;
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