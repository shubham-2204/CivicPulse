namespace CivicPulse.Domain.Enums;

public enum ImageContentType
{
    Png,
    Jpeg,
}

public static class ImageContentTypeLiteral
{
    private static readonly StoredLiteralMap<ImageContentType> _map = new(
    [
        (ImageContentType.Png, "image/png"),
        (ImageContentType.Jpeg, "image/jpeg"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(ImageContentType contentType) => _map.ToLiteral(contentType);

    public static ImageContentType FromLiteral(string literal) => _map.FromLiteral(literal);
}
