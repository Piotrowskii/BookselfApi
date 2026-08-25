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
        
        var countryProvider = (ICountryProvider)validationContext.GetService(typeof(ICountryProvider))
            ?? new CountryProvider();
        
        bool isValid = countryProvider.GetCountries()
            .Any(c => c.Alpha2Code.ToString().Equals(countryCode, StringComparison.OrdinalIgnoreCase));
        
        if (isValid)
        {
            return ValidationResult.Success;
        }
        
        return new ValidationResult("Invalid Country");
    }
}