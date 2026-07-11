using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Bookself.Entities;

public class Member
{
    public required string Id {get; set;}
    public string? ImageUrl {get; set;}
    public required string DisplayName {get; set;}
    public DateTime Created {get; set;} = DateTime.UtcNow;
    public string? Description {get; set;}
    public required string Country {get; set;}

    //nav
    public List<MemberFriend> Friendships { get; set; } = [];
    public List<MemberBook> Books {get; set;} = [];
    public List<Bookshelf> BookShelves {get; set;} = [];
    public required SyncInfo SyncInfo {get; set;}

    [ForeignKey(nameof(Id))]
    public AppUser AppUser {get; set;} = null!;
}

