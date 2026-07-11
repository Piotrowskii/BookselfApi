using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Bookself.Entities;

public class SyncInfo
{
    [Key]
    [ForeignKey(nameof(Member))]
    public required string MemberId { get; set; }
    
    public DateTime? LastSyncDate { get; set; }
    public Guid? SyncToken { get; set; }
    
    //nav
    public required Member Member {get; set;}
}