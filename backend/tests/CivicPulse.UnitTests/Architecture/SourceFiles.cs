using System.Text.RegularExpressions;

namespace CivicPulse.UnitTests.Architecture;

internal sealed record SourceFile(string RelativePath, string Code);

internal static partial class SourceFiles
{
    private static readonly string[] _generatedFolders =
    [
        Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar,
        Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar,
    ];

    public static IReadOnlyList<SourceFile> In(string projectName)
    {
        var directory = RepositoryLayout.ProductionProjectDirectory(projectName);
        return Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsInGeneratedFolder(path))
            .Select(path => new SourceFile(
                Path.GetRelativePath(RepositoryLayout.Root, path),
                WithoutComments(File.ReadAllText(path))))
            .ToList();
    }

    public static IEnumerable<SourceFile> InAllProductionProjects() =>
        RepositoryLayout.ProductionProjects.SelectMany(In);

    // Comments are removed so that a comment which mentions a forbidden call is not reported.
    // A string literal that contains "//" is also cut, which can only hide a match, never invent one.
    private static string WithoutComments(string code) => CommentPattern().Replace(code, string.Empty);

    private static bool IsInGeneratedFolder(string path) =>
        _generatedFolders.Any(folder => path.Contains(folder, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex(@"//[^\r\n]*|/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();
}
