using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GameRules.Api.Services;

public static class SlugGenerator
{
    /// <summary>Turns "1000 Bommen en Granaten!" into "1000-bommen-en-granaten".</summary>
    public static string Generate(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Strip diacritics (é -> e).
        var normalized = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        var slug = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");   // remove invalid chars
        slug = Regex.Replace(slug, @"[\s-]+", "-").Trim('-'); // collapse whitespace/dashes
        return slug;
    }
}
