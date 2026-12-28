using CivicPulse.Domain;

namespace CivicPulse.UnitTests.TestDoubles;

/// <summary>Deterministic <see cref="IRandomSource"/> for tests.</summary>
public sealed class FakeRandomSource : IRandomSource
{
    private readonly byte[] _bytes;
    private int _offset;

    public FakeRandomSource(params byte[] bytes)
    {
        _bytes = bytes.Length == 0 ? [0] : bytes;
    }

    public void Fill(Span<byte> destination)
    {
        for (var i = 0; i < destination.Length; i++)
        {
            destination[i] = _bytes[_offset % _bytes.Length];
            _offset++;
        }
    }
}
