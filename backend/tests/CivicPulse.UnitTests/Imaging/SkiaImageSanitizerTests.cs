using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Imaging;
using SkiaSharp;

namespace CivicPulse.UnitTests.Imaging;

public sealed class SkiaImageSanitizerTests
{
    private static readonly byte[] _jpegExifToken = "Exif"u8.ToArray();
    private readonly SkiaImageSanitizer _sanitizer = new();

    [Theory]
    [Trait("Req", "IMP-108")]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    public async Task Valid_png_and_jpeg_reencode(SKEncodedImageFormat format)
    {
        var input = Draw(320, 240, format);
        var result = await _sanitizer.SanitizeAsync(input, TestContext.Current.CancellationToken);
        Assert.True(result.Bytes.Length > 0);
        Assert.Equal(320, result.Width);
        Assert.Equal(240, result.Height);
        Assert.Equal(
            format == SKEncodedImageFormat.Png ? ImageContentType.Png : ImageContentType.Jpeg,
            result.ContentType);
    }

    [Fact]
    [Trait("Req", "IMP-108")]
    [Trait("Req", "BR-EVD-02")]
    public async Task Jpeg_hostile_markers_are_removed()
    {
        var raw = Draw(64, 64, SKEncodedImageFormat.Jpeg);
        var hostile = InjectJpegJunk(raw);
        var result = await _sanitizer.SanitizeAsync(hostile, TestContext.Current.CancellationToken);
        Assert.False(ContainsBytes(result.Bytes, _jpegExifToken));
        Assert.False(ContainsMarker(result.Bytes, 0xFE));
        Assert.False(HasTrailingAfterJpeg(result.Bytes));
    }

    [Fact]
    [Trait("Req", "IMP-108")]
    public async Task Empty_and_unsupported_and_dimensions_map_to_photo_errors()
    {
        Assert.Equal(
            ErrorCodes.PhotoMissing.Code,
            (await Assert.ThrowsAsync<ValidationException>(() =>
                _sanitizer.SanitizeAsync(ReadOnlyMemory<byte>.Empty, TestContext.Current.CancellationToken))).ErrorCode);
        Assert.Equal(
            ErrorCodes.PhotoTooLarge.Code,
            (await Assert.ThrowsAsync<ValidationException>(() =>
                _sanitizer.SanitizeAsync(new byte[SkiaImageSanitizer.PhotoMaxBytes + 1], TestContext.Current.CancellationToken))).ErrorCode);
        Assert.Equal(
            ErrorCodes.PhotoNotAnImage.Code,
            (await Assert.ThrowsAsync<ValidationException>(() =>
                _sanitizer.SanitizeAsync("not-an-image"u8.ToArray(), TestContext.Current.CancellationToken))).ErrorCode);

        var wide = Draw(5001, 10, SKEncodedImageFormat.Png);
        Assert.Equal(
            ErrorCodes.PhotoDimensionsExceeded.Code,
            (await Assert.ThrowsAsync<ValidationException>(() =>
                _sanitizer.SanitizeAsync(wide, TestContext.Current.CancellationToken))).ErrorCode);
    }

    [Theory]
    [Trait("Req", "IMP-108")]
    [Trait("Req", "BR-EVD-01")]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    public async Task Truncated_image_is_unreadable(SKEncodedImageFormat format)
    {
        var input = Draw(320, 240, format);
        Assert.True(input.Length > 64);
        var truncated = input.AsSpan(0, input.Length - 32).ToArray();
        var error = (await Assert.ThrowsAsync<ValidationException>(() =>
            _sanitizer.SanitizeAsync(truncated, TestContext.Current.CancellationToken))).ErrorCode;
        Assert.True(
            error == ErrorCodes.PhotoUnreadable.Code || error == ErrorCodes.PhotoNotAnImage.Code,
            $"Unexpected code {error.Value}");
    }

    private static byte[] Draw(int w, int h, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format, format == SKEncodedImageFormat.Jpeg ? 90 : 100);
        return encoded!.ToArray();
    }

    private static byte[] InjectJpegJunk(byte[] jpeg)
    {
        var com = new byte[] { 0xFF, 0xFE, 0x00, 0x04, (byte)'x', (byte)'y' };
        var soi = 2;
        var withCom = new byte[jpeg.Length + com.Length + 4];
        Buffer.BlockCopy(jpeg, 0, withCom, 0, soi);
        Buffer.BlockCopy(com, 0, withCom, soi, com.Length);
        Buffer.BlockCopy(jpeg, soi, withCom, soi + com.Length, jpeg.Length - soi);
        withCom[^4] = (byte)'t';
        withCom[^3] = (byte)'r';
        withCom[^2] = (byte)'a';
        withCom[^1] = (byte)'i';
        return withCom;
    }

    private static bool ContainsBytes(byte[] haystack, byte[] needle)
    {
        for (var i = 0; i <= haystack.Length - needle.Length; i++)
        {
            var match = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsMarker(byte[] jpeg, byte marker)
    {
        for (var i = 0; i < jpeg.Length - 1; i++)
        {
            if (jpeg[i] == 0xFF && jpeg[i + 1] == marker)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTrailingAfterJpeg(byte[] jpeg)
    {
        for (var i = jpeg.Length - 2; i >= 0; i--)
        {
            if (jpeg[i] == 0xFF && jpeg[i + 1] == 0xD9)
            {
                return i + 2 < jpeg.Length;
            }
        }

        return true;
    }
}
