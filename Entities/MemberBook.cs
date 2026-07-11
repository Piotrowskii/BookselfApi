using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Abstractions;

namespace Bookself.Entities;
public class MemberBook : SyncEntity
{
    public required bool IsFavourite {get; set;}
    public required string Title {get; set;}
    public List<String> Authors {get; set;} = [];
    public required MemberBookStatus BookStatus {get; set;}
    public required DateTime AddedAt {get; set;}

    //nav
    public string? Isbn { get; set; }
    public IsbnBook? IsbnBook {get; set;}
    public required string MemberId {get; set;}
    public Member Member { get; set; } = null!;
    public Guid? ShelfBookId {get; set;}
    public ShelfBook? ShelfBook {get; set;}

}