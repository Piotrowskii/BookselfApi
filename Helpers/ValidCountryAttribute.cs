using System.ComponentModel.DataAnnotations;
using Nager.Country;

namespace Bookself.Helpers;

public class ValidCountryAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success;
        }

        var countryCode = value.ToString()!.ToUpper();
        
        if (Enum.TryParse<Alpha2Code>(countryCode, true, out _))
        {
            return ValidationResult.Success;
        }
        
        return new ValidationResult("Invalid Country");
    }
}