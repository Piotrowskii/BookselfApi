using System.Text.RegularExpressions;
using Bookself.Services.Interfaces;
using Bookself.DTOs;
using System.Xml.Linq;
using HtmlAgilityPack;
using System.Net;
using Bookself.Entities.Enums;

namespace Bookself.Services;

public class EIsbnService(HttpClient httpClient, ILogger<EIsbnService> logger) : IBookProvider
{
    public bool IsFallback => false;
    public int Priority => 2;
    public BookSource Source => BookSource.EIsbn;
    
    public async Task<IsbnBookDetailsDto?> GetBookByIsbnAsync(string isbn)
    {
        var requestUri = $"https://e-isbn.pl/IsbnWeb/api.xml?isbn={isbn}&short=0"; // Enforce short=0 for full ONIX tags
        logger.LogInformation("Calling e-Isbn API: {RequestUri}", requestUri);

        var response = await httpClient.GetAsync(requestUri);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            logger.LogError("e-Isbn API error {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
            throw new HttpRequestException("e-Isbn API is currently unavailable or returned an error.");
        }

        var content = await response.Content.ReadAsStringAsync();
        return ParseOnixToDto(content, isbn);
    }

    private IsbnBookDetailsDto? ParseOnixToDto(string content, string isbn)
    {
        var xml = XDocument.Parse(content);
        var root = xml.Root!;
        var ns = root.Name.Namespace; // Gets the namespace from xml file

        var product = root.Elements(ns + "Product").FirstOrDefault();
        if (product == null) return null;

        var dto = new IsbnBookDetailsDto
        {
            Isbn = isbn,
            Title = "Unknown Title",
            Authors = []
        };

        // Descriptive detail (Title, Authors, Language)
        var descriptiveDetail = product.Element(ns + "DescriptiveDetail");
        if (descriptiveDetail != null)
        {
            var titleDetail = descriptiveDetail.Elements(ns + "TitleDetail")
                .FirstOrDefault(t => t.Element(ns + "TitleType")?.Value == "01");

            var title = titleDetail?.Element(ns + "TitleElement")?.Element(ns + "TitleText")?.Value;
            if (!string.IsNullOrWhiteSpace(title)) dto.Title = title;

            var authors = new List<string>();
            foreach (var contributor in descriptiveDetail.Elements(ns + "Contributor"))
            {
                var name = contributor.Element(ns + "PersonName")?.Value
                    ?? contributor.Element(ns + "PersonNameInverted")?.Value
                    ?? $"{contributor.Element(ns + "NamesBeforeKey")?.Value} {contributor.Element(ns + "KeyNames")?.Value}".Trim();

                if (!string.IsNullOrWhiteSpace(name)) authors.Add(name);
            }
            dto.Authors = authors;

            dto.Language = descriptiveDetail.Elements(ns + "Language")
                .FirstOrDefault(l => l.Element(ns + "LanguageRole")?.Value == "01")?.Element(ns + "LanguageCode")?.Value;
        }

        // Collateral detail (Description, Cover image)
        var collateralDetail = product.Element(ns + "CollateralDetail");
        if (collateralDetail != null)
        {
            var textContent = collateralDetail.Elements(ns + "TextContent")
                .FirstOrDefault(t => t.Element(ns + "TextType")?.Value == "03")
                ?? collateralDetail.Elements(ns + "TextContent")
                    .FirstOrDefault(t => t.Element(ns + "TextType")?.Value == "02");
            
            var rawDescription = textContent?.Element(ns + "Text")?.Value;
            dto.Description = StripHtml(rawDescription);

            var coverResource = collateralDetail.Elements(ns + "SupportingResource")
                .FirstOrDefault(r => r.Element(ns + "ResourceContentType")?.Value == "01");
            
            dto.CoverUrl = coverResource?.Element(ns +"ResourceVersion")?.Element(ns + "ResourceLink")?.Value;
        }

        // Publishing detail (Publisher, Publishing date)
        var publishingDetail = product.Element(ns + "PublishingDetail");
        if (publishingDetail != null)
        {
            dto.Publisher = publishingDetail.Element(ns + "Publisher")?.Element(ns + "PublisherName")?.Value;

            var pubDate = publishingDetail.Elements(ns + "PublishingDate")
                .FirstOrDefault(d => d.Element(ns + "PublishingDateRole")?.Value == "01")?.Element(ns + "Date")?.Value;

            dto.YearPublished = ParsePublishedDateYear(pubDate);
        }
        return dto;
    }

    private int? ParsePublishedDateYear(string? publishedDate)
    {
        if (string.IsNullOrWhiteSpace(publishedDate) || publishedDate.Length < 4) return null;
        if (int.TryParse(publishedDate.AsSpan(0, 4), out int year)) return year;
        return null;
    }

    private string? StripHtml(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return input;

        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(input);

        var maliciousNodes = htmlDoc.DocumentNode.SelectNodes("//script | //style");
        if (maliciousNodes != null)
        {
            foreach (var node in maliciousNodes)
            {
                node.Remove();
            }
        }

        var safeHtml = htmlDoc.DocumentNode.InnerHtml;
        
        var text = Regex.Replace(safeHtml, "<.*?>", " ");

        text = WebUtility.HtmlDecode(text);

        text = text.Replace("__", "");

        text = Regex.Replace(text, @"\s+", " ");

        return text.Trim();
    }
}
