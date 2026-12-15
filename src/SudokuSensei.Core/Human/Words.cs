namespace SudokuSensei.Core.Human;

/// <summary>Small helpers for writing explanations.</summary>
internal static class Words
{
    /// <summary>"8", "4 and 8", "1, 3, 4 and 8".</summary>
    public static string List<T>(IReadOnlyList<T> items, string separator = ", ")
    {
        var text = items.Select(i => i?.ToString() ?? "").ToList();
        return text.Count switch
        {
            0 => "",
            1 => text[0],
            _ => string.Join(separator, text.Take(text.Count - 1)) + " and " + text[^1],
        };
    }

    public static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>"a 7", but "an 8".</summary>
    public static string WithArticle(int digit) => digit == 8 ? "an 8" : $"a {digit}";
}
