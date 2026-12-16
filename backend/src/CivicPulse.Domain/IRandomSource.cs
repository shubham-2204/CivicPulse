namespace CivicPulse.Domain;

/// <summary>Randomness for reference numbers (TRD 6.5). Crypto in production; deterministic fake in tests.</summary>
public interface IRandomSource
{
    void Fill(Span<byte> destination);
}
