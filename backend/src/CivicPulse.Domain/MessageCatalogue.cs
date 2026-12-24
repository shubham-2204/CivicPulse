using System.Diagnostics.CodeAnalysis;
using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain;

/// <summary>
/// Resolves an <see cref="ErrorCode"/> to its English default detail text (TRD 6.4, NFR-MNT-05).
/// Registered as a singleton when the composition root is wired (IMP-043).
/// </summary>
[SuppressMessage(
    "Performance",
    "CA1822:Mark members as static",
    Justification = "Instance type so the composition root can register it as a singleton (TRD 6.7).")]
public sealed class MessageCatalogue
{
    public string GetEnglishDetail(ErrorCode code) => ErrorCodes.GetRequired(code).EnglishDetail;

    public ErrorClass GetErrorClass(ErrorCode code) => ErrorCodes.GetRequired(code).Class;
}
