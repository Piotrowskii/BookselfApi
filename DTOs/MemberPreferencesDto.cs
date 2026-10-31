using System.ComponentModel.DataAnnotations;
using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class MemberPreferencesDto
{
    [EnumDataType(typeof(ProfileVisibility))]
    public ProfileVisibility ProfileVisibility { get; set; } = ProfileVisibility. CanViewAll;
    
    [EnumDataType(typeof(BookSourceLanguage))]
    public BookSourceLanguage? PreferredLanguage { get; set; }
}