using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Abstractions;

namespace Bookself.Entities;
public class ShelfBook : SyncEntity
{
    public required int Order {get; set;}

    //nav
    public required Guid MemberBookId { get; set; }
    public MemberBook MemberBook {get; set;} = null!;
    public required Guid ShelfId {get; set;}
    public Shelf Shelf {get; set;} = null!;
}