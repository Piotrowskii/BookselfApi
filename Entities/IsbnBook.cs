using System.ComponentModel.DataAnnotations;

namespace Bookself.Entities;
public class IsbnBook
{
    [Key]
    [MaxLength(20)]
    public required string Isbn {get; set;}
    [MaxLength(500)]
    public required string Title {get; set;}
    [MaxLength(5000)]
    public string? Description {get; set;}
    [MaxLength(300)]
    public string? Publisher {get; set;}
    public int? YearPublished {get; set;}
    [MaxLength(10)]
    public string? Language {get; set;}
    public string? CoverUrl { get; set; }
    public List<String> Authors {get; set;} = [];

    //nav
    public List<MemberBook> MemberBooks { get; set; } = [];
}

