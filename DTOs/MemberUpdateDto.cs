using System.ComponentModel.DataAnnotations;
using Bookself.Helpers;

namespace Bookself.DTOs;

public class MemberUpdateDto
{
    [StringLength(50, MinimumLength = 2)]
    public string? DisplayName { get; set; }
    [StringLength(500)]
    public string? Description { get; set; }
    
    [ValidCountry]
    [StringLength(2)]
    public string? Country { get; set; }
}