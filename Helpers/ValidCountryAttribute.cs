using System.ComponentModel.DataAnnotations;
using System.Globalization;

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

        if (countryCode == "NONE")
        {
            return ValidationResult.Success;
        }

        var validCountries = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Select(c => new RegionInfo(c.Name).TwoLetterISORegionName)
            .Distinct()
            .ToHashSet();

        if (validCountries.Contains(countryCode))
        {
            return ValidationResult.Success;
        }
        
        return new ValidationResult("Invalid Country");
    }
}