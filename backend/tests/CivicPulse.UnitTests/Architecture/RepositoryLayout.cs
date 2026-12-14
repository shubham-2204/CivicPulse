namespace CivicPulse.UnitTests.Architecture;

internal static class RepositoryLayout
{
    public const string DomainProject = "CivicPulse.Domain";
    public const string ApplicationProject = "CivicPulse.Application";
    public const string InfrastructureProject = "CivicPulse.Infrastructure";
    public const string ApiProject = "CivicPulse.Api";

    private static readonly Lazy<string> _root = new(FindRoot);

    public static IReadOnlyList<string> ProductionProjects { get; } =
        [DomainProject, ApplicationProject, InfrastructureProject, ApiProject];

    public static string Root => _root.Value;

    public static string ProductionProjectDirectory(string projectName) =>
        Path.Combine(Root, "backend", "src", projectName);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException(
                "The repository root (the folder holding global.json) was not found above the test output folder.");
    }
}
