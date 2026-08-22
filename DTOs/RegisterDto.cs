using System.ComponentModel.DataAnnotations;
using Bookself.Helpers;

namespace Bookself.DTOs;

public class RegisterDto
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string DisplayName { get; set; } = "";
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = "";
    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
    [ValidCountry]
    [StringLength(2)]
    public string? Country { get; set; }
}