using System.ComponentModel.DataAnnotations;
using Bookself.Helpers;
using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class RegisterDto
{
    [Required]
    public string DisplayName { get; set; } = "";
    [Required]
    [EmailAddress]
    public string Email { get; set; } = "";
    [Required]
    [MinLength(8)]
    public string Password { get; set; } = "";
    [ValidCountry]
    public string? CountryCode { get; set; }
    [EnumDataType(typeof(BookSourceLanguage))]
    public BookSourceLanguage? PreferredLanguage { get; set; }
}