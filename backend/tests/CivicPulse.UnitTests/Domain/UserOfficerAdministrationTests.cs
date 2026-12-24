using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Domain;

public sealed class UserOfficerAdministrationTests
{
    [Fact]
    [Trait("Req", "IMP-133")]
    public void CreateOfficer_is_enabled_with_department()
    {
        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        var officer = User.CreateOfficer(
            "  Officer@Example.COM ",
            "hash",
            "  Desk Officer  ",
            departmentId: 3,
            now);

        Assert.Equal(UserRole.Officer, officer.Role);
        Assert.True(officer.Enabled);
        Assert.Equal(3, officer.DepartmentId);
        Assert.Equal("officer@example.com", officer.Email);
        Assert.Equal("Desk Officer", officer.DisplayName);
    }

    [Fact]
    [Trait("Req", "IMP-133")]
    public void AdministrationEvent_create_leaves_note_null()
    {
        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        var row = AdministrationEvent.Create(
            AdministrationEventCode.OfficerCreated,
            actorUserId: 1,
            targetUserId: 2,
            now);

        Assert.Equal(AdministrationEventCode.OfficerCreated, row.EventCode);
        Assert.Null(row.Note);
        Assert.Equal(1, row.ActorUserId);
        Assert.Equal(2, row.TargetUserId);
    }
}
