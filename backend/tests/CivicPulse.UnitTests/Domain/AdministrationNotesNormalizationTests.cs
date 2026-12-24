using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.UnitTests.Domain;

public sealed class AdministrationNotesNormalizationTests
{
    private static readonly DateTime _nowUtc = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   \t\r\n  ")]
    [Trait("Req", "DBO-02")]
    [Trait("Req", "IMP-133")]
    public void AdministrationEvent_Create_normalizes_null_empty_and_whitespace_notes_to_null(string? input)
    {
        var audit = AdministrationEvent.Create(
            AdministrationEventCode.OfficerCreated,
            actorUserId: 1,
            targetUserId: 2,
            createdAtUtc: _nowUtc,
            note: input);

        Assert.Null(audit.Note);
    }

    [Fact]
    [Trait("Req", "DBO-02")]
    [Trait("Req", "IMP-133")]
    public void AdministrationEvent_Create_trims_non_empty_note_and_rejects_overlong_note()
    {
        var audit = AdministrationEvent.Create(
            AdministrationEventCode.OfficerDisabled,
            actorUserId: 1,
            targetUserId: 2,
            createdAtUtc: _nowUtc,
            note: "  Administrative note with padding  ");

        Assert.Equal("Administrative note with padding", audit.Note);

        var overlong = new string('x', AdministrationEvent.NoteMaxLength + 1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AdministrationEvent.Create(
                AdministrationEventCode.OfficerEnabled,
                actorUserId: 1,
                targetUserId: 2,
                createdAtUtc: _nowUtc,
                note: overlong));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\n ")]
    [Trait("Req", "DBO-02")]
    public void ComplaintEventWriter_normalizes_null_empty_and_whitespace_user_notes_to_null(string? input)
    {
        var transition = ComplaintStateMachine.All.First(t => t.Action == ComplaintAction.Assign);

        var row = ComplaintEventWriter.Create(
            complaintId: 10,
            transition,
            actorUserId: 1,
            utcNow: _nowUtc,
            userNote: input,
            subjectName: "Officer One");

        Assert.Null(row.Note);
    }

    [Fact]
    [Trait("Req", "DBO-02")]
    public void ComplaintEventWriter_trims_non_empty_user_note()
    {
        var transition = ComplaintStateMachine.All.First(t => t.Action == ComplaintAction.Assign);

        var row = ComplaintEventWriter.Create(
            complaintId: 10,
            transition,
            actorUserId: 1,
            utcNow: _nowUtc,
            userNote: "  Assigned to ward team  ",
            subjectName: "Officer One");

        Assert.Equal("Assigned to ward team", row.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData("  hi  ")]
    [Trait("Req", "DBO-02")]
    public void NoteRules_rejects_null_empty_whitespace_and_short_notes_and_trims_valid_notes(string? invalid)
    {
        Assert.False(NoteRules.TryNormalize(invalid, out var rejected));
        Assert.Equal(string.Empty, rejected);

        Assert.True(NoteRules.TryNormalize("  Valid administrator note  ", out var trimmed));
        Assert.Equal("Valid administrator note", trimmed);
    }
}
