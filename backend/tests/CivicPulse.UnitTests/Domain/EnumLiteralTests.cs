using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Domain;

// The stored literal list of each value set equals DATABASE_SCHEMA 14.4 (and 8.8 for events).
public sealed class EnumLiteralTests
{
    [Fact]
    [Trait("Req", "DB-14.4")]
    public void UserRole_LiteralsMatchDatabase()
    {
        Assert.Equal(
            ["CITIZEN", "OFFICER", "ADMINISTRATOR"],
            UserRoleLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void ComplaintStatus_LiteralsMatchDatabase()
    {
        Assert.Equal(
            ["REPORTED", "ASSIGNED", "IN_PROGRESS", "RESOLVED", "CLOSED", "REJECTED"],
            ComplaintStatusLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void EvidencePurpose_LiteralsMatchDatabase()
    {
        Assert.Equal(["ORIGINAL", "REPAIR"], EvidencePurposeLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void ComplaintEventCode_LiteralsMatchDatabase()
    {
        Assert.Equal(
            [
                "REPORTED",
                "ASSIGNED",
                "REASSIGNED",
                "REJECTED",
                "WORK_STARTED",
                "PROGRESS_UPDATE",
                "REPAIR_SUBMITTED",
                "CITIZEN_CONFIRMED",
                "REOPENED",
                "DELETED",
                "RESTORED",
            ],
            ComplaintEventCodeLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void Language_LiteralsMatchDatabase()
    {
        Assert.Equal(["en", "hi"], LanguageLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void ThemePreference_LiteralsMatchDatabase()
    {
        Assert.Equal(["light", "dark", "system"], ThemePreferenceLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void NoteKind_LiteralsMatchDatabase()
    {
        Assert.Equal(["USER", "SYSTEM"], NoteKindLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void AdministrationEventCode_LiteralsMatchDatabase()
    {
        Assert.Equal(
            ["OFFICER_CREATED", "OFFICER_ENABLED", "OFFICER_DISABLED"],
            AdministrationEventCodeLiteral.All);
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void ImageContentType_LiteralsMatchDatabase()
    {
        Assert.Equal(["image/png", "image/jpeg"], ImageContentTypeLiteral.All);
    }

    [Fact]
    [Trait("Req", "BR-PRI-04")]
    public void Priority_HasTheThreeDerivedValues()
    {
        Assert.Equal(["LOW", "MEDIUM", "HIGH"], PriorityLiteral.All);
    }

    [Theory]
    [Trait("Req", "DB-14.4")]
    [InlineData(ComplaintStatus.Reported, "REPORTED")]
    [InlineData(ComplaintStatus.Assigned, "ASSIGNED")]
    [InlineData(ComplaintStatus.InProgress, "IN_PROGRESS")]
    [InlineData(ComplaintStatus.Resolved, "RESOLVED")]
    [InlineData(ComplaintStatus.Closed, "CLOSED")]
    [InlineData(ComplaintStatus.Rejected, "REJECTED")]
    public void ComplaintStatus_RoundTrips(ComplaintStatus status, string literal)
    {
        Assert.Equal(literal, ComplaintStatusLiteral.ToLiteral(status));
        Assert.Equal(status, ComplaintStatusLiteral.FromLiteral(literal));
    }

    [Theory]
    [Trait("Req", "DB-14.4")]
    [InlineData(UserRole.Citizen, "CITIZEN")]
    [InlineData(UserRole.Officer, "OFFICER")]
    [InlineData(UserRole.Administrator, "ADMINISTRATOR")]
    public void UserRole_RoundTrips(UserRole role, string literal)
    {
        Assert.Equal(literal, UserRoleLiteral.ToLiteral(role));
        Assert.Equal(role, UserRoleLiteral.FromLiteral(literal));
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void FromLiteral_RejectsUnknownValues()
    {
        Assert.Throws<ArgumentException>(() => ComplaintStatusLiteral.FromLiteral("UNKNOWN"));
        Assert.Throws<ArgumentException>(() => UserRoleLiteral.FromLiteral("ADMIN"));
        Assert.Throws<ArgumentException>(() => LanguageLiteral.FromLiteral("EN"));
    }

    [Fact]
    [Trait("Req", "DB-14.4")]
    public void EveryEnumMember_HasALiteral()
    {
        Assert.Equal(Enum.GetValues<ComplaintStatus>().Length, ComplaintStatusLiteral.All.Count);
        Assert.Equal(Enum.GetValues<UserRole>().Length, UserRoleLiteral.All.Count);
        Assert.Equal(Enum.GetValues<EvidencePurpose>().Length, EvidencePurposeLiteral.All.Count);
        Assert.Equal(Enum.GetValues<ComplaintEventCode>().Length, ComplaintEventCodeLiteral.All.Count);
        Assert.Equal(Enum.GetValues<Language>().Length, LanguageLiteral.All.Count);
        Assert.Equal(Enum.GetValues<ThemePreference>().Length, ThemePreferenceLiteral.All.Count);
        Assert.Equal(Enum.GetValues<Priority>().Length, PriorityLiteral.All.Count);
    }
}
