using System.Globalization;
using Bookself.DTOs;
using Bookself.Services;
using Bookself.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Bookself.Controllers;

public class CountriesController(ILocationService locationService) : BaseApiController
{
    [HttpGet]
    public ActionResult<IEnumerable<CountryDto>> GetCountries()
    {
        var countries = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Select(c => new RegionInfo(c.Name))
            .GroupBy(r => r.TwoLetterISORegionName)
            .Select(g => g.First())
            .Select(r => new CountryDto
            {
                Code = r.TwoLetterISORegionName,
                Name = r.NativeName
            })
            .OrderBy(c => c.Name)
            .ToList();
        
        return Ok(countries);
    }

    [HttpGet("detect")]
    public async Task<ActionResult<CountryDto>> DetectUserCountry()
    {
        var ipAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
        
        // To test if detecting country via IP works:
        // 1. Comment the line above
        // 2. Uncomment any of the following lines:
        // var ipAddress = "8.8.8.8"; // Google servers (US)
        // var ipAddress = "146.255.90.0"; // (MK)
        // var ipAddress = "2.24.0.0"; // (DE)
        // var ipAddress = "115.146.126.0"; // (VN)
        
        var countryCode = await locationService.GetCountryCodeAsync(ipAddress);

        return Ok(new CountryDto
        {
            Code = countryCode ?? "PL"
        });
    }
}