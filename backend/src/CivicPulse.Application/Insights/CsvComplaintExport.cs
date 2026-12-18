using System.Globalization;
using System.Text;
using CivicPulse.Application.Locations;
using CivicPulse.Domain;

namespace CivicPulse.Application.Insights;

/// <summary>One CSV data row for API-41 (TRD §9.11, §17.6).</summary>
public sealed record CsvComplaintRow(
    string Reference,
    string Title,
    string Category,
    string Department,
    string Status,
    string Zone,
    string Address,
    double Latitude,
    double Longitude,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime DueAt,
    bool Overdue,
    bool Anonymous);

/// <summary>UTF-8 BOM CSV writer with quoted, formula-safe cells (TD-26, BR-INS-06).</summary>
public static class CsvComplaintExport
{
    public static readonly string[] Header =
    [
        "Reference",
        "Title",
        "Category",
        "Department",
        "Status",
        "Zone",
        "Address",
        "Latitude",
        "Longitude",
        "Created UTC",
        "Updated UTC",
        "Due UTC",
        "Overdue (Yes/No)",
        "Anonymous (Yes/No)",
    ];

    private static readonly byte[] _utf8Bom = [0xEF, 0xBB, 0xBF];

    public static byte[] Write(IReadOnlyList<CsvComplaintRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var builder = new StringBuilder();
        AppendRow(builder, Header);
        foreach (var row in rows)
        {
            AppendRow(builder, Cells(row));
        }

        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var output = new byte[_utf8Bom.Length + body.Length];
        Buffer.BlockCopy(_utf8Bom, 0, output, 0, _utf8Bom.Length);
        Buffer.BlockCopy(body, 0, output, _utf8Bom.Length, body.Length);
        return output;
    }

    public static string ZoneName(IGazetteer gazetteer, string zoneCode)
    {
        ArgumentNullException.ThrowIfNull(gazetteer);
        ArgumentException.ThrowIfNullOrWhiteSpace(zoneCode);

        if (string.Equals(zoneCode, ZoneResolver.OtherZoneCode, StringComparison.Ordinal))
        {
            return ZoneResolver.OtherNameEn;
        }

        var zone = gazetteer.Zones.FirstOrDefault(z =>
            string.Equals(z.Code, zoneCode, StringComparison.Ordinal));
        return zone?.NameEn ?? zoneCode;
    }

    private static string[] Cells(CsvComplaintRow row) =>
    [
        row.Reference,
        row.Title,
        row.Category,
        row.Department,
        row.Status,
        row.Zone,
        row.Address,
        row.Latitude.ToString(CultureInfo.InvariantCulture),
        row.Longitude.ToString(CultureInfo.InvariantCulture),
        FormatUtc(row.CreatedAt),
        FormatUtc(row.UpdatedAt),
        FormatUtc(row.DueAt),
        row.Overdue ? "Yes" : "No",
        row.Anonymous ? "Yes" : "No",
    ];

    private static void AppendRow(StringBuilder builder, string[] cells)
    {
        for (var i = 0; i < cells.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(CsvCell.Format(cells[i]));
        }

        builder.Append("\r\n");
    }

    private static string FormatUtc(DateTime value)
    {
        var utc = DateTime.SpecifyKind(
            value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
            DateTimeKind.Utc);
        return utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
