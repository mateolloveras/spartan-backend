using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SpartanGym.Infrastructure.Persistence.Conversions;

public sealed class SnakeCaseEnumConverter<TEnum> : ValueConverter<TEnum, string>
    where TEnum : struct, Enum
{
    public SnakeCaseEnumConverter() : base(value => ToStorage(value), text => FromStorage(text))
    {
    }

    private static string ToStorage(TEnum value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

    private static TEnum FromStorage(string text) => Enum.GetValues<TEnum>().Single(value => ToStorage(value) == text);
}
