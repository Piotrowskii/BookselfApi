namespace Bookself.Helpers;

public class IsbnConverter
{
    public static string NormalizeAndConvertToIsbn13(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn)) return string.Empty;
        
        var cleanIsbn = isbn.Replace("-", "").Replace(" ", "").Trim().ToUpper();
        
        if (cleanIsbn.Length == 13) return cleanIsbn;
        
        if (cleanIsbn.Length != 10) return cleanIsbn;

        string prefix = "978" + cleanIsbn.Substring(0, 9);

        int sum = 0;
        for (int i = 0; i < 12; i++)
        {
            int digit = prefix[i] - '0';
            sum += (i % 2 == 0) ? digit * 1 : digit * 3;
        }

        int checksum = 10 - (sum % 10);
        if (checksum == 10) checksum = 0;

        return prefix + checksum;
    }
}