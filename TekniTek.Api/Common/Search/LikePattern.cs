namespace TekniTek.Api.Common.Search;

/// <summary>Construye patrones LIKE/ILIKE escapando comodines del texto del usuario.</summary>
public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Contains(string term)
    {
        var escaped = term
            .Replace(EscapeCharacter, EscapeCharacter + EscapeCharacter)
            .Replace("%", EscapeCharacter + "%")
            .Replace("_", EscapeCharacter + "_");
        return $"%{escaped}%";
    }
}
