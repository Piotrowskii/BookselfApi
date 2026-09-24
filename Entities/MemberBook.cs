using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Abstractions;
using Bookself.Entities.Enums;

namespace Bookself.Entities;
public class MemberBook : SyncEntity
{
    public required FavouriteStatus FavouriteStatus { get; set; } = FavouriteStatus.None;
    public required string Title {get; set;}
    public List<String> Authors {get; set;} = [];
    public required MemberBookStatus BookStatus {get; set;}
    public required DateTime AddedAt {get; set;}

    //nav
    public string? Isbn { get; set; }
    public Guid? IsbnBookId { get; set; }
    public IsbnBook? IsbnBook { get; set; }
    public required string MemberId {get; set;}
    public Member Member { get; set; } = null!;
    public List<ShelfBook> ShelfBooks { get; set; } = [];

}