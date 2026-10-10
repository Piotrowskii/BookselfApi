using Bookself.DTOs;
using Bookself.Entities;
using Bookself.Entities.Enums;
using Bookself.Extensions;

namespace Bookself.Helpers;

public static class IsbnBookMerger
{
    public static BookSourceLanguage ResolveGroup(IReadOnlyCollection<IsbnBook> variants, BookSourceLanguage? preferred)
    {
        if (preferred != null && variants.Any(v => v.Source.GetLanguage() == preferred))
            return preferred.Value;

        if (variants.Any(v => v.Source.GetLanguage() == BookSourceLanguage.English))
            return BookSourceLanguage.English;

        return variants.First().Source.GetLanguage();
    }

    public static IsbnBookDetailsDto? Merge(IEnumerable<IsbnBook> variants, BookSourceLanguage? preferred)
    {
        var all = variants.ToList();
        if (all.Count == 0) return null;

        var group = ResolveGroup(all, preferred);
        var ordered = all
            .Where(v => v.Source.GetLanguage() == group)
            .OrderBy(v => v.Source.GetMergePriority())
            .ToList();

        var first = ordered[0];

        return new IsbnBookDetailsDto
        {
            Isbn = first.Isbn,
            Title = ordered.Select(v => v.Title)
                        .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t) && t != "Unknown Title")
                    ?? first.Title,
            Description = Pick(ordered, v => v.Description),
            Publisher = Pick(ordered, v => v.Publisher),
            Language = Pick(ordered, v => v.Language),
            CoverUrl = Pick(ordered, v => v.CoverUrl),
            YearPublished = ordered.Select(v => v.YearPublished).FirstOrDefault(y => y != null),
            Authors = ordered.Select(v => v.Authors).FirstOrDefault(a => a.Count > 0) ?? [],
            BookSources = ordered.Select(v => v.Source).ToList(),
            UpdatedAt = ordered.Max(v => v.UpdatedAt)
        };
    }

    private static string? Pick(IEnumerable<IsbnBook> ordered, Func<IsbnBook, string?> selector)
        => ordered.Select(selector).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
}