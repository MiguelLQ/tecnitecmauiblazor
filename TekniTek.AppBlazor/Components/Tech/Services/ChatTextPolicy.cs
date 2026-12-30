using System.Globalization;

namespace TekniTek.AppBlazor.Components.Tech.Services;

public static class ChatTextPolicy
{
    public const string InvalidMessage = "No se permiten emojis, caracteres de control ni símbolos especiales sospechosos en el chat.";

    public static bool IsValid(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        foreach (var character in text)
        {
            var category = char.GetUnicodeCategory(character);
            if (category is UnicodeCategory.Control
                or UnicodeCategory.Format
                or UnicodeCategory.PrivateUse
                or UnicodeCategory.Surrogate
                or UnicodeCategory.OtherNotAssigned
                or UnicodeCategory.MathSymbol
                or UnicodeCategory.CurrencySymbol
                or UnicodeCategory.ModifierSymbol
                or UnicodeCategory.OtherSymbol)
                return false;
        }

        return true;
    }
}
