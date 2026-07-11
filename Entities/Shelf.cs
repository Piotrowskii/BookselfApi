using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Abstractions;

namespace Bookself.Entities;
public class Shelf : SyncEntity
{
    public required int Order {get; set;}

    //nav
    public required Guid BookshelfId {get; set;}
    public Bookshelf Bookshelf {get; set;} = null!;
    public List<ShelfBook> Books {get; set;} = [];
}