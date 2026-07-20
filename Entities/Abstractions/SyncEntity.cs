using System.ComponentModel.DataAnnotations;

namespace Bookself.Entities.Abstractions;

public abstract class SyncEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsDeleted { get; set; } = false;

    public long RowVersion { get; set; }
}