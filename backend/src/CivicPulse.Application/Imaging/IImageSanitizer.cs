using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Imaging;

/// <summary>Header-first validation and metadata-free re-encode (TRD §15).</summary>
public interface IImageSanitizer
{
    SanitizedImage Sanitize(ReadOnlySpan<byte> bytes, CancellationToken cancellationToken = default);
}

public sealed record SanitizedImage(
    byte[] Bytes,
    ImageContentType ContentType,
    int Width,
    int Height);
