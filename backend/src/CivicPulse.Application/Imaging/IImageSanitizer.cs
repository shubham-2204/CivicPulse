using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Imaging;

/// <summary>Header-first validation and metadata-free re-encode (TRD §15).</summary>
public interface IImageSanitizer
{
    Task<SanitizedImage> SanitizeAsync(
        ReadOnlyMemory<byte> bytes,
        CancellationToken cancellationToken = default);
}

public sealed record SanitizedImage(
    byte[] Bytes,
    ImageContentType ContentType,
    int Width,
    int Height);
