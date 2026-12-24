using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CivicPulse.Infrastructure.Persistence.Conversions;

/// <summary>
/// Stores and restores <see cref="DateTime"/> values as UTC (TRD 13.4, TD-17).
/// MySQL <c>DATETIME(6)</c> has no zone; the converter forces <see cref="DateTimeKind.Utc"/> on read.
/// </summary>
public sealed class UtcDateTimeValueConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeValueConverter()
        : base(
            toProvider => ToUtc(toProvider),
            fromProvider => DateTime.SpecifyKind(fromProvider, DateTimeKind.Utc))
    {
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
}
