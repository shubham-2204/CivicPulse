using System.Text.RegularExpressions;
using static CivicPulse.UnitTests.Architecture.RepositoryLayout;

namespace CivicPulse.UnitTests.Architecture;

// Architecture rules of TRD 6.2 and 27.3. The projects and source files are read from the repository,
// so a forbidden reference or call added later fails here.
public sealed partial class ArchitectureTests
{
    private static readonly Dictionary<string, string[]> _allowedProjectReferences = new()
    {
        [DomainProject] = [],
        [ApplicationProject] = [DomainProject],
        [InfrastructureProject] = [ApplicationProject, DomainProject],
        [ApiProject] = [ApplicationProject, InfrastructureProject, DomainProject],
    };

    // The permitted readers of the fingerprint key (TRD 12.2). The key is not read by anything yet:
    // both classes are created in Phase 3, which completes this rule.
    private static readonly string[] _fingerprintKeyReaders =
    [
        "HmacReporterFingerprint.cs",
        "SecretsStartupValidator.cs",
    ];

    [Theory]
    [Trait("Req", "TD-06")]
    [InlineData(DomainProject)]
    [InlineData(ApplicationProject)]
    [InlineData(InfrastructureProject)]
    [InlineData(ApiProject)]
    public void Project_ReferencesOnlyProjectsTheLayerTableAllows(string project)
    {
        var references = ProjectFile.Load(project).ProjectReferences;

        Assert.Empty(references.Except(_allowedProjectReferences[project]));
    }

    [Fact]
    [Trait("Req", "TD-45")]
    public void Domain_HasNoPackageOrFrameworkReferences()
    {
        var project = ProjectFile.Load(DomainProject);

        Assert.Equal("Microsoft.NET.Sdk", project.Sdk);
        Assert.Empty(project.PackageReferences);
        Assert.Empty(project.FrameworkReferences);
    }

    [Fact]
    [Trait("Req", "TD-45")]
    public void Application_ReferencesNoPackageExceptEntityFrameworkCore()
    {
        var project = ProjectFile.Load(ApplicationProject);

        Assert.Empty(project.PackageReferences.Except(["Microsoft.EntityFrameworkCore"]));
    }

    [Fact]
    [Trait("Req", "TD-45")]
    public void Application_DoesNotReferenceAspNetCore()
    {
        var project = ProjectFile.Load(ApplicationProject);

        Assert.Equal("Microsoft.NET.Sdk", project.Sdk);
        Assert.Empty(project.FrameworkReferences);
    }

    [Fact]
    [Trait("Req", "TD-06")]
    public void Controllers_DoNotReferenceTheDatabaseContext()
    {
        var offenders = SourceFiles.In(ApiProject)
            .Where(file => IsController(file))
            .Where(file => ContainsWord(file.Code, "CivicPulseDbContext"))
            .Select(file => file.RelativePath);

        Assert.Empty(offenders);
    }

    [Fact]
    [Trait("Req", "TD-17")]
    public void ProductionCode_ReadsTheClockOnlyThroughTimeProvider()
    {
        var offenders = SourceFiles.InAllProductionProjects()
            .Where(file => DirectClockRead().IsMatch(file.Code))
            .Select(file => file.RelativePath);

        Assert.Empty(offenders);
    }

    [Fact]
    [Trait("Req", "TD-14")]
    public void FingerprintKey_IsReferencedOnlyByItsTwoPermittedClasses()
    {
        var offenders = SourceFiles.InAllProductionProjects()
            .Where(file => ContainsWord(file.Code, "FingerprintKey"))
            .Where(file => !_fingerprintKeyReaders.Contains(Path.GetFileName(file.RelativePath)))
            .Select(file => file.RelativePath);

        Assert.Empty(offenders);
    }

    [Fact]
    public void SourceScan_SeesTheApiEntryPoint()
    {
        var apiFiles = SourceFiles.In(ApiProject).Select(file => Path.GetFileName(file.RelativePath));

        Assert.Contains("Program.cs", apiFiles);
    }

    private static bool IsController(SourceFile file) =>
        file.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal)
        || ControllerDeclaration().IsMatch(file.Code);

    private static bool ContainsWord(string code, string word) =>
        Regex.IsMatch(code, $@"\b{Regex.Escape(word)}\b");

    [GeneratedRegex(@"class\s+\w+\s*:\s*(ControllerBase|Controller)\b")]
    private static partial Regex ControllerDeclaration();

    [GeneratedRegex(@"\b(DateTime|DateTimeOffset)\s*\.\s*(UtcNow|Now|Today)\b")]
    private static partial Regex DirectClockRead();
}
