using System.Text;
using CivicPulse.Application.Insights;
using CivicPulse.Domain;

namespace CivicPulse.UnitTests.Insights;

public sealed class CsvComplaintExportTests
{
    [Fact]
    [Trait("Req", "IMP-155")]
    [Trait("Req", "TD-26")]
    [Trait("Req", "BR-INS-05")]
    public void Write_emits_bom_crlf_quoted_header_in_prd_order()
    {
        var bytes = CsvComplaintExport.Write(Array.Empty<CsvComplaintRow>());
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.EndsWith("\r\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', text.Replace("\r\n", string.Empty, StringComparison.Ordinal));

        var header = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)[0];
        Assert.Equal(
            string.Join(',', CsvComplaintExport.Header.Select(CsvCell.Format)),
            header);
        Assert.Equal("Reference", CsvComplaintExport.Header[0]);
        Assert.Equal("Anonymous (Yes/No)", CsvComplaintExport.Header[^1]);
        Assert.Equal(14, CsvComplaintExport.Header.Length);
    }

    [Theory]
    [InlineData("=cmd|' /C calc'!A0")]
    [InlineData("+1")]
    [InlineData("-1")]
    [InlineData("@SUM(1)")]
    [InlineData("   =hidden")]
    [InlineData("\tTAB")]
    [InlineData("\rCR")]
    [InlineData("\nLF")]
    [InlineData("say \"hi\", there")]
    [InlineData("सड़क")]
    [Trait("Req", "EC-50")]
    [Trait("Req", "BR-INS-06")]
    public void Write_quotes_and_neutralises_hostile_titles(string title)
    {
        var row = Sample(title);
        var bytes = CsvComplaintExport.Write([row]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains(CsvCell.Format(title), text, StringComparison.Ordinal);
        Assert.Contains("\r\n\"", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "TA-15")]
    public void Write_formats_timestamps_as_utc_with_z()
    {
        var created = new DateTime(2026, 12, 13, 9, 30, 0, DateTimeKind.Utc);
        var row = Sample("Road repair") with
        {
            CreatedAt = created,
            UpdatedAt = created,
            DueAt = created,
        };
        var bytes = CsvComplaintExport.Write([row]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("\"2026-12-13T09:30:00Z\"", text, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "BR-INS-06")]
    public void Write_applies_formula_protection_to_numeric_cells()
    {
        var row = Sample("Road repair") with { Longitude = -1 };
        var bytes = CsvComplaintExport.Write([row]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("\"'-1\"", text, StringComparison.Ordinal);
    }

    private static CsvComplaintRow Sample(string title) =>
        new(
            "CP-2026-CSVTEST0001",
            title,
            "Roads",
            "Roads and Infrastructure",
            "REPORTED",
            "Other areas",
            "Near the gate",
            26.9,
            75.8,
            new DateTime(2026, 12, 13, 9, 30, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 13, 9, 30, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 14, 9, 30, 0, DateTimeKind.Utc),
            false,
            false);
}
