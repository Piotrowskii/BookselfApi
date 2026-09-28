using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Enums;

namespace Bookself.Entities;
public class IsbnBook
{
    [Key] 
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Isbn { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Publisher { get; set; }
    public int? YearPublished { get; set; }
    public string? Language { get; set; }
    public DateTime? CoverLastCheckedAt { get; set; }
    public List<String> Authors { get; set; } = [];
    public List<string> Subjects { get; set; } = [];
    public required List<BookSource> Sources { get; set; } = [];

    //nav
    public List<MemberBook> MemberBooks { get; set; } = [];
    public List<BookCover> Covers { get; set; } = [];
}

