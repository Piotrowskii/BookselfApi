using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Enums;

namespace Bookself.Entities;

public class BookCover
{
    [Key] public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Url { get; set; }
    public required string Isbn { get; set; }
    public required BookSource Source { get; set; }
}