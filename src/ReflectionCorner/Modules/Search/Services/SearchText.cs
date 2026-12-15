using System.Globalization;
using System.Text;

namespace ReflectionCorner.Modules.Search.Services;

/// <summary>
/// Text matching rules for search. Everything ignores case and diacritics ("mașină" = "masina");
/// review type names also accept small typos ("masina" finds "masini").
/// </summary>
public static class SearchText
{
    /// <summary>Lower-case, diacritics removed, whitespace collapsed to single spaces and trimmed.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;

        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace && builder.Length > 0)
                    builder.Append(' ');
                lastWasSpace = true;
                continue;
            }

            builder.Append(char.ToLowerInvariant(c));
            lastWasSpace = false;
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>True when <paramref name="query"/> is part of <paramref name="text"/>, ignoring case and diacritics.</summary>
    public static bool Contains(string? text, string? query)
    {
        var q = Normalize(query);
        return q.Length > 0 && Normalize(text).Contains(q, StringComparison.Ordinal);
    }

    /// <summary>
    /// True when <paramref name="query"/> matches a review type name: part of the name (ignoring case,
    /// diacritics and spaces), or close to the name, one of its words or its beginning
    /// (1 typo from 5 letters, 2 typos from 8 letters).
    /// </summary>
    public static bool MatchesTypeName(string? typeName, string? query)
    {
        var name = Normalize(typeName);
        var q = Normalize(query);
        if (q.Length == 0 || name.Length == 0)
            return false;

        if (name.Contains(q, StringComparison.Ordinal)
            || name.Replace(" ", "").Contains(q.Replace(" ", ""), StringComparison.Ordinal))
            return true;

        var allowedTypos = q.Length >= 8 ? 2 : q.Length >= 5 ? 1 : 0;
        if (allowedTypos == 0)
            return false;

        foreach (var candidate in name.Split(' ').Prepend(name))
        {
            if (EditDistance(candidate, q) <= allowedTypos)
                return true;

            // Still typing: compare with the start of a longer word ("podcasd" ~ "podcast|s").
            if (candidate.Length > q.Length && EditDistance(candidate[..q.Length], q) <= allowedTypos)
                return true;
        }

        return false;
    }

    /// <summary>Levenshtein distance (insertions, deletions, substitutions).</summary>
    private static int EditDistance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
            previous[j] = j;

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}
