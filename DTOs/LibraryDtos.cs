namespace Bookself.DTOs;

public class MemberLibraryDto
{
    public required string MemberId { get; set; }
    public required string DisplayName { get; set; }
    public string? ImageUrl { get; set; }
    public List<LibraryBookshelfDto> Bookshelves { get; set; } = [];
}

public class LibraryBookshelfDto
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public required int Order { get; set; }
    public required int BookWidth { get; set; }
    public List<LibraryShelfDto> Shelves { get; set; } = [];
}

public class BookshelfNameDto
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
}

public class LibraryShelfDto
{
    public required Guid Id { get; set; }
    public required int Order { get; set; }
    public List<LibraryBookDto> Books { get; set; } = [];
}

public class LibraryBookDto
{
    public required Guid Id { get; set; }
    public required int Order { get; set; }
    public required string Title { get; set; }
    public List<string> Authors { get; set; } = [];
    public required MemberBookStatus BookStatus { get; set; }
    public int NumberOfCopies { get; set; } = 1;
    public string? Isbn { get; set; }
    public string? CoverUrl { get; set; }
}
