namespace CivicPulse.Domain.Errors;

/// <summary>
/// Stable identifier of an application error. The catalogue of known codes is ErrorCodes.
/// </summary>
public readonly record struct ErrorCode(string Value)
{
    public override string ToString() => Value;
}
