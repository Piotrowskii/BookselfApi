using Bookself.Services.Interfaces;

namespace Bookself.Services;

public class LocationService(HttpClient httpClient) : ILocationService
{
    public async Task<string?> GetCountryCodeAsync(string? ipAddress)
    {
        if (string.IsNullOrEmpty(ipAddress) || ipAddress == "::1" || ipAddress == "127.0.0.1" || ipAddress == "0.0.0.0")
        {
            return "PL";
        }

        try
        {
            //Free plan of ip-api is for non-commercial use only.
            var response =
                await httpClient.GetFromJsonAsync<IpApiResponse>(
                    $"http://ip-api.com/json/{ipAddress}?fields=countryCode");
            Console.WriteLine($"Calling ip-api with IP: {ipAddress}"); // Log for debugging
            return response?.CountryCode ?? "PL";
        }
        catch
        {
            return "PL";
        }
    }

    private class IpApiResponse
    {
        public string? CountryCode { get; set; }
    }
}