using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Bookself.Entities;

public class Member
{
    public required string Id {get; set;}
    public string? ImageUrl {get; set;}
    [MaxLength(50)]
    public required string DisplayName {get; set;}
    public DateTime Created {get; set;} = DateTime.UtcNow;
    [MaxLength(500)]
    public string? Description {get; set;}
    [MaxLength(2)]
    public string? Country {get; set;}

    //nav
    public List<MemberFriend> Friendships { get; set; } = [];
    public List<MemberBook> Books {get; set;} = [];
    public List<Bookshelf> BookShelves {get; set;} = [];

    [ForeignKey(nameof(Id))]
    public AppUser AppUser {get; set;} = null!;
}

