using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace CivicPulse.Api.Spa;

/// <summary>Hides index.html from the static-file middleware so the nonce-bearing entry page is served instead.</summary>
public sealed class ExcludeIndexHtmlFileProvider : IFileProvider
{
    private readonly IFileProvider _inner;

    public ExcludeIndexHtmlFileProvider(IFileProvider inner)
    {
        _inner = inner;
    }

    public IDirectoryContents GetDirectoryContents(string subpath) =>
        _inner.GetDirectoryContents(subpath);

    public IFileInfo GetFileInfo(string subpath)
    {
        if (IsIndexHtml(subpath))
        {
            return new NotFoundFileInfo(subpath);
        }

        return _inner.GetFileInfo(subpath);
    }

    public IChangeToken Watch(string filter) => _inner.Watch(filter);

    private static bool IsIndexHtml(string subpath)
    {
        var normalized = subpath.Replace('\\', '/').TrimStart('/');
        return string.Equals(normalized, "index.html", StringComparison.OrdinalIgnoreCase);
    }
}
