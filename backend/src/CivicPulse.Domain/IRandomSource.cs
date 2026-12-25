namespace CivicPulse.Domain;

/// <summary>Randomness for reference numbers. Crypto in production; deterministic fake in tests.</summary>
public interface IRandomSource
{
    void Fill(Span<byte> destination);
}
