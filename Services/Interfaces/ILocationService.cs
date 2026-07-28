namespace Bookself.Services.Interfaces;

public interface ILocationService
{
    Task<string?> GetCountryCodeAsync(string? ipaddress);
}