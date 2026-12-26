using System.Globalization;
using System.Text;

namespace Magazine.Site;

public static class Slugs
{
    /// <summary>Turns a title into the last part of an address: "Crème brûlée, twice" becomes "creme-brulee-twice".</summary>
    public static string Of(string? title)
    {
        var slug = new StringBuilder();
        foreach (var letter in (title ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                slug.Append(letter);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark && slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        return slug.ToString().TrimEnd('-');
    }
}
