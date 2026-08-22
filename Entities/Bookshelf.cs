using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Abstractions;

namespace Bookself.Entities;
public class Bookshelf : SyncEntity
{
    [MaxLength(100)]
    public required string Name {get; set;}

    //nav
    public required string MemberId {get; set;}
    public Member Member {get; set;} = null!;
    public List<Shelf> Shelves { get; set; } = [];

}