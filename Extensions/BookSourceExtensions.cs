using Bookself.Entities.Enums;

namespace Bookself.Extensions;

public static class BookSourceExtensions
{
    public static BookSourceLanguage GetLanguage(this BookSource source) => source switch
    {
        BookSource.PolishNationalLibrary => BookSourceLanguage.Polish,
        BookSource.EIsbn => BookSourceLanguage.Polish,
        BookSource.OpenLibrary => BookSourceLanguage.English,
        BookSource.GoogleBooks => BookSourceLanguage.English,
        _ => BookSourceLanguage.English
    };
}