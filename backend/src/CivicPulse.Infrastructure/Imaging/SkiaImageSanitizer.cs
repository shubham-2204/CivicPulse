using CivicPulse.Application.Imaging;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using SkiaSharp;

namespace CivicPulse.Infrastructure.Imaging;

/// <summary>
/// Header-first validation and Variant-B untagged re-encode (TRD §15.3–15.4, S07-B).
/// </summary>
public sealed class SkiaImageSanitizer : IImageSanitizer
{
    // TA-01: "5 MB" means 5 MiB.
    public const int PhotoMaxBytes = 5 * 1024 * 1024;
    public const int PhotoMaxSidePixels = 5000;
    public const int PhotoMaxTotalPixels = 12_000_000;

    private static readonly SemaphoreSlim _concurrency = new(2, 2);
    private static readonly SKSamplingOptions _sampling = new(SKFilterMode.Nearest, SKMipmapMode.None);

    public async Task<SanitizedImage> SanitizeAsync(
        ReadOnlyMemory<byte> bytes,
        CancellationToken cancellationToken = default)
    {
        if (bytes.IsEmpty)
        {
            throw new ValidationException(ErrorCodes.PhotoMissing);
        }

        if (bytes.Length > PhotoMaxBytes)
        {
            throw new ValidationException(ErrorCodes.PhotoTooLarge);
        }

        await _concurrency.WaitAsync(cancellationToken);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return SanitizeCore(bytes.ToArray(), cancellationToken);
        }
        finally
        {
            _concurrency.Release();
        }
    }

    private static SanitizedImage SanitizeCore(byte[] bytes, CancellationToken cancellationToken)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            throw new ValidationException(ErrorCodes.PhotoNotAnImage);
        }

        var format = codec.EncodedFormat;
        if (format is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg))
        {
            throw new ValidationException(ErrorCodes.PhotoFormatUnsupported);
        }

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0
            || height <= 0
            || width > PhotoMaxSidePixels
            || height > PhotoMaxSidePixels
            || (long)width * height > PhotoMaxTotalPixels)
        {
            throw new ValidationException(ErrorCodes.PhotoDimensionsExceeded);
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Variant B: decode into an untagged surface so the encoder does not re-emit ICC/APP2.
        var decodeInfo = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var decoded = new SKBitmap(decodeInfo);
        var pixels = codec.GetPixels(decodeInfo, decoded.GetPixels());
        if (pixels != SKCodecResult.Success)
        {
            throw new ValidationException(ErrorCodes.PhotoUnreadable);
        }

        using var oriented = Orient(decoded, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(oriented);
        var quality = format == SKEncodedImageFormat.Jpeg ? 90 : 100;
        using var encoded = image.Encode(format, quality)
            ?? throw new ValidationException(ErrorCodes.PhotoUnreadable);

        var output = encoded.ToArray();
        if (output.Length == 0)
        {
            throw new ValidationException(ErrorCodes.PhotoUnreadable);
        }

        return new SanitizedImage(
            output,
            format == SKEncodedImageFormat.Png ? ImageContentType.Png : ImageContentType.Jpeg,
            oriented.Width,
            oriented.Height);
    }

    private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return source.Copy() ?? throw new ValidationException(ErrorCodes.PhotoUnreadable);
        }

        var swap = origin is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;

        var outW = swap ? source.Height : source.Width;
        var outH = swap ? source.Width : source.Height;
        var info = new SKImageInfo(outW, outH, SKColorType.Rgba8888, SKAlphaType.Premul);
        var result = new SKBitmap(info);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Translate(outW, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.Translate(outW, outH);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Translate(0, outH);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.Translate(0, outW);
                canvas.RotateDegrees(-90);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(outH, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(outH, outW);
                canvas.RotateDegrees(90);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, outW);
                canvas.RotateDegrees(-90);
                break;
            default:
                canvas.DrawImage(SKImage.FromBitmap(source), 0, 0, _sampling);
                return result;
        }

        using var sourceImage = SKImage.FromBitmap(source);
        canvas.DrawImage(sourceImage, 0, 0, _sampling);
        return result;
    }
}
