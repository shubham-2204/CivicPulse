using System.Xml.Linq;

namespace CivicPulse.UnitTests.Architecture;

internal sealed record ProjectFile(
    string Sdk,
    IReadOnlyCollection<string> ProjectReferences,
    IReadOnlyCollection<string> PackageReferences,
    IReadOnlyCollection<string> FrameworkReferences)
{
    public static ProjectFile Load(string projectName)
    {
        var path = Path.Combine(
            RepositoryLayout.ProductionProjectDirectory(projectName),
            projectName + ".csproj");
        var root = XDocument.Load(path).Root
            ?? throw new InvalidOperationException($"{path} has no root element.");

        return new ProjectFile(
            root.Attribute("Sdk")?.Value ?? string.Empty,
            IncludesOf(root, "ProjectReference").Select(ProjectNameOf).ToList(),
            IncludesOf(root, "PackageReference").ToList(),
            IncludesOf(root, "FrameworkReference").ToList());
    }

    private static IEnumerable<string> IncludesOf(XElement root, string elementName) =>
        root.Descendants(elementName)
            .Select(element => element.Attribute("Include")?.Value)
            .OfType<string>();

    private static string ProjectNameOf(string includePath) =>
        Path.GetFileNameWithoutExtension(includePath.Replace('\\', '/'));
}
