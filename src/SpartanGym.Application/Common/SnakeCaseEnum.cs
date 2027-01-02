using System.Text.Json;

namespace SpartanGym.Application.Common;

public static class SnakeCaseEnum
{
    // Coincidencia exacta con la forma del contrato: sin números ni otras mayúsculas
    public static TEnum? Parse<TEnum>(string? value) where TEnum : struct, Enum
    {
        foreach (var member in Enum.GetValues<TEnum>())
        {
            if (string.Equals(JsonNamingPolicy.SnakeCaseLower.ConvertName(member.ToString()), value, StringComparison.Ordinal))
                return member;
        }

        return null;
    }
}
