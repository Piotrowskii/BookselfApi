using System.ComponentModel.DataAnnotations;

namespace Bookself.DTOs;

public class RegisterDto
{
    [Required]
    public string DisplayName { get; set; } = "";
    [Required]
    [EmailAddress]
    public string Email { get; set; } = "";
    [Required]
    [MinLength(4)]
    public string Password { get; set; } = "";
    [Required]
    public string Country { get; set; } = string.Empty;
}