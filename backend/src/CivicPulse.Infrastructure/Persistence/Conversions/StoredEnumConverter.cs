using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CivicPulse.Infrastructure.Persistence.Conversions;

/// <summary>Maps Domain enums to the exact MySQL CHECK literals (DATABASE_SCHEMA §14.4, DBO-03).</summary>
internal static class StoredEnumConverter
{
    public static ValueConverter<TEnum, string> For<TEnum>(
        Func<TEnum, string> toLiteral,
        Func<string, TEnum> fromLiteral)
        where TEnum : struct, Enum
        => new(value => toLiteral(value), literal => fromLiteral(literal));

    public static ValueConverter<TEnum?, string?> ForNullable<TEnum>(
        Func<TEnum, string> toLiteral,
        Func<string, TEnum> fromLiteral)
        where TEnum : struct, Enum
        => new(
            value => value.HasValue ? toLiteral(value.Value) : null,
            literal => literal == null ? null : fromLiteral(literal));
}
