using System.ComponentModel.DataAnnotations;

namespace Bookself.Entities;
public class IsbnBook
{
    [Key]
    public required string Isbn {get; set;}
    public required string Title {get; set;}
    public string? Description {get; set;}
    public string? Publisher {get; set;}
    public int? YearPublished {get; set;}
    public string? Language {get; set;}
    public string? CoverUrl { get; set; }
    public List<String> Authors {get; set;} = [];

    //nav
    public List<MemberBook> MemberBooks { get; set; } = [];
}

