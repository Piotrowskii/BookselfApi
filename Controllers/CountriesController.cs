using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace Bookself.Controllers;

public class CountriesController : BaseApiController
{
    [HttpGet]
    public ActionResult<IEnumerable<object>> GetCountries()
    {
        var countries = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Select(c => new RegionInfo(c.Name))
            .GroupBy(r => r.TwoLetterISORegionName)
            .Select(g => g.First())
            .Select(r => new
            {
                Code = r.TwoLetterISORegionName,
                Name = r.NativeName
            })
            .OrderBy(c => c.Name)
            .ToList();

        var result = countries.Prepend(new { Code = "NONE", Name = "Prefer not to say" });
        
        return Ok(result);
    }
}