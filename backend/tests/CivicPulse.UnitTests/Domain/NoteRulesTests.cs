using CivicPulse.Domain.Complaints;

namespace CivicPulse.UnitTests.Domain;

public sealed class NoteRulesTests
{
    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    [Trait("Req", "BR-LIF-05")]
    public void TryNormalize_LengthBoundaries(int length, bool expected)
    {
        var submitted = new string('a', length);
        var ok = NoteRules.TryNormalize(submitted, out var trimmed);
        Assert.Equal(expected, ok);
        if (expected)
        {
            Assert.Equal(submitted, trimmed);
        }
    }

    [Fact]
    [Trait("Req", "EC-44")]
    public void TryNormalize_WhitespaceOnly_Fails()
    {
        Assert.False(NoteRules.TryNormalize("     ", out _));
    }

    [Fact]
    [Trait("Req", "EC-44")]
    public void TryNormalize_SpacesWithShortContent_Fails()
    {
        Assert.False(NoteRules.TryNormalize("   ab  ", out _));
    }

    [Fact]
    [Trait("Req", "BR-LIF-05")]
    public void TryNormalize_TrimsAndStoresTrimmed()
    {
        Assert.True(NoteRules.TryNormalize("  hello  ", out var trimmed));
        Assert.Equal("hello", trimmed);
    }

    [Fact]
    [Trait("Req", "BR-LIF-05")]
    public void TryNormalize_Devanagari_CountsAsUtf16Units()
    {
        var note = "कार्य पूर्ण";
        Assert.True(note.Length >= 5);
        Assert.True(NoteRules.TryNormalize(note, out var trimmed));
        Assert.Equal(note, trimmed);
    }

    [Fact]
    [Trait("Req", "TA-02")]
    public void TryNormalize_SupplementaryPlane_CountsAsTwoUnits()
    {
        // U+1F600 😀 is one Unicode scalar, two UTF-16 code units.
        var emoji = char.ConvertFromUtf32(0x1F600);
        Assert.Equal(2, emoji.Length);

        // 2 + 3 ASCII = 5 UTF-16 units after trim → valid.
        Assert.True(NoteRules.TryNormalize(emoji + "abc", out var trimmed));
        Assert.Equal(emoji + "abc", trimmed);

        // 500 pairs = 1,000 units → valid; 501 pairs = 1,002 → invalid.
        var exactly1000 = string.Concat(Enumerable.Repeat(emoji, 500));
        Assert.Equal(1000, exactly1000.Length);
        Assert.True(NoteRules.TryNormalize(exactly1000, out _));

        var over = exactly1000 + emoji;
        Assert.Equal(1002, over.Length);
        Assert.False(NoteRules.TryNormalize(over, out _));
    }
}
