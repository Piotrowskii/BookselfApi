using Bookself.Helpers;

namespace Bookself.DTOs;

public class MemberUpdateDto
{
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    
    [ValidCountry]
    public string? CountryCode { get; set; }
}