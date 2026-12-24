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

    // Permitted references to the fingerprint key name (TRD 12.2):
    // HMAC reader and start-up validator (Phase 3), plus the options binding surface (IMP-043).
    private static readonly string[] _fingerprintKeyReaders =
    [
        "HmacReporterFingerprint.cs",
        "SecretsStartupValidator.cs",
        "SecurityOptions.cs",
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
    public void Application_ReferencesOnlyEntityFrameworkCoreAndDiAbstractions()
    {
        var project = ProjectFile.Load(ApplicationProject);

        Assert.Empty(
            project.PackageReferences.Except(
            [
                "Microsoft.EntityFrameworkCore",
                "Microsoft.Extensions.DependencyInjection.Abstractions",
            ]));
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
    public void Application_DoesNotEmbedApiRouteLiterals()
    {
        var offenders = SourceFiles.In(ApplicationProject)
            .Where(file => file.Code.Contains("/api/", StringComparison.Ordinal))
            .Select(file => file.RelativePath);

        Assert.Empty(offenders);
    }

    [Fact]
    [Trait("Req", "TD-06")]
    public void Controllers_DoNotReferenceTheDatabaseContext()
    {
        var offenders = SourceFiles.In(ApiProject)
            .Where(file => IsController(file))
            .Where(file => ContainsWord(file.Code, "CivicPulseDbContext")
                || ContainsWord(file.Code, "IApplicationDbContext")
                || ContainsWord(file.Code, "CivicPulse.Application.Persistence"))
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
    [Trait("Req", "TD-45")]
    public void ProductionAssemblies_ContainNoFakeTypes()
    {
        var offenders = SourceFiles.InAllProductionProjects()
            .Where(file => FakeTypeDeclaration().IsMatch(file.Code))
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

    [GeneratedRegex(@"\b(class|record|struct|interface)\s+Fake\w*")]
    private static partial Regex FakeTypeDeclaration();
}
