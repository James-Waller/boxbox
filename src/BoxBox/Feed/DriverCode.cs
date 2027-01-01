using System.Text;

namespace BoxBox.Feed;

internal static class DriverCode
{
    private const int Length = 3;

    public static string? FromName(string? name)
    {
        string? lastWord = name?
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(KeepCasedLetters)
            .LastOrDefault(word => word.Length > 0);

        return lastWord?[..Math.Min(Length, lastWord.Length)].ToUpperInvariant();
    }

    private static string KeepCasedLetters(string word) =>
        string.Concat(word
            .Normalize(NormalizationForm.FormD)
            .Where(character => char.IsUpper(character) || char.IsLower(character)));
}
