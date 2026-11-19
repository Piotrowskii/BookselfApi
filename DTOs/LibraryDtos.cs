namespace Bookself.DTOs;

public class BookshelfNameDto
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public required int Order { get; set; }
}
