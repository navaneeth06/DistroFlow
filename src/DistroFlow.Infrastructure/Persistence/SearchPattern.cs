namespace DistroFlow.Infrastructure.Persistence;

public static class SearchPattern
{
    public const string EscapeCharacter = "\\";

    // Escape the user's own % and _ so they match literally instead of acting as wildcards.
    public static string Contains(string term)
    {
        var escaped = term
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter)
            .Replace("%", EscapeCharacter + "%")
            .Replace("_", EscapeCharacter + "_");

        return $"%{escaped}%";
    }
}
