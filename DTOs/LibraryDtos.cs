namespace Bookself.DTOs;

public class MemberLibraryDto
{
    public string MemberId { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public List<LibraryBookshelfDto> Bookshelves { get; set; } = [];
}

public class LibraryBookshelfDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null;
    public List<LibraryShelfDto> Shelves { get; set; } = [];
}

public class LibraryShelfDto
{
    public Guid Id { get; set; }
    public int Order { get; set; }
    public List<LibraryBookDto> Books { get; set; } = [];
}

public class LibraryBookDto
{
    public Guid Id { get; set; }
    public int Order { get; set; }
    public string Title { get; set; } = null!;
    public List<string> Authors { get; set; } = [];
    public MemberBookStatus BookStatus { get; set; }
    public string? Isbn { get; set; }
    public string? CoverUrl { get; set; }
}
