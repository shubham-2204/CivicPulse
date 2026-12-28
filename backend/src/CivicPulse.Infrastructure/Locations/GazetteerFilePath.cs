namespace CivicPulse.Infrastructure.Locations;

/// <summary>
/// Resolves <c>Locations:FilePath</c>. A relative path is taken from the application directory, where the
/// build copies <c>Config/jaipur-places.json</c>, so the result does not depend on the working directory.
/// </summary>
public static class GazetteerFilePath
{
    public static string Resolve(string configuredPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configuredPath);
        return Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));
    }
}
