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

        var withFallback = ordered
            .Concat(all
                .Where(v => v.Source.GetLanguage() != group)
                .OrderBy(v => v.Source.GetMergePriority()))
            .ToList();
        
        var first = ordered[0];

        var titleSource = withFallback.FirstOrDefault(v => HasTitle(v.Title));
        var authorsSource = withFallback.FirstOrDefault(v => v.Authors.Count > 0);
        var coverSource = withFallback.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v.CoverUrl));

        if (titleSource == null || authorsSource == null) return null;
        
        var used = ordered
            .Concat(new[] { titleSource, authorsSource, coverSource }.OfType<IsbnBook>())
            .Distinct()
            .ToList();

        return new IsbnBookDetailsDto
        {
            Isbn = first.Isbn,
            Title = titleSource?.Title ?? first.Title,
            Description = Pick(ordered, v => v.Description),
            Publisher = Pick(ordered, v => v.Publisher),
            Language = Pick(ordered, v => v.Language),
            CoverUrl = coverSource?.CoverUrl,
            YearPublished = ordered.Select(v => v.YearPublished).FirstOrDefault(y => y != null),
            Authors = authorsSource?.Authors ?? [],
            BookSources = used.Select(v => v.Source).ToList(),
            UpdatedAt = used.Max(v => v.UpdatedAt)
        };
    }

    private static bool HasTitle(string? title)
        => !string.IsNullOrWhiteSpace(title) && title != "Unknown Title";

    private static string? Pick(IEnumerable<IsbnBook> ordered, Func<IsbnBook, string?> selector)
        => ordered.Select(selector).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));
}