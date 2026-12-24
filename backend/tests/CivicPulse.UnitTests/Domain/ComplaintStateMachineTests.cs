using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.UnitTests.Domain;

public sealed class ComplaintStateMachineTests
{
    private static readonly ComplaintAction[] _allActions = Enum.GetValues<ComplaintAction>();
    private static readonly ComplaintStatus[] _allStatuses = Enum.GetValues<ComplaintStatus>();
    private static readonly ComplaintActorKind[] _allActors = Enum.GetValues<ComplaintActorKind>();

    [Fact]
    [Trait("Req", "IMP-102")]
    [Trait("Req", "BR-LIF-01")]
    public void Exhaustive_status_by_action_is_allowed_or_refused()
    {
        foreach (var status in _allStatuses)
        {
            foreach (var action in _allActions)
            {
                var allowed = ComplaintStateMachine.TryGet(action, status, out var transition);
                if (allowed)
                {
                    Assert.NotNull(transition);
                    Assert.Equal(action, transition!.Action);
                    Assert.Equal(status, transition.FromStatus);
                }
                else
                {
                    var ex = Assert.Throws<ConflictException>(
                        () => ComplaintStateMachine.Require(action, status));
                    Assert.True(
                        ex.ErrorCode.Value is "STATUS_CONFLICT"
                            or "ASSIGN_STATUS_CONFLICT"
                            or "REJECT_STATUS_CONFLICT");
                }
            }
        }
    }

    [Theory]
    [Trait("Req", "IMP-102")]
    [Trait("Req", "FR-LIF-11")]
    [InlineData(ComplaintActorKind.Administrator, ComplaintStatus.Reported, new[] { ComplaintAction.Assign, ComplaintAction.Reject })]
    [InlineData(ComplaintActorKind.Administrator, ComplaintStatus.Assigned, new[] { ComplaintAction.Reassign })]
    [InlineData(ComplaintActorKind.AssignedOfficer, ComplaintStatus.Assigned, new[] { ComplaintAction.StartWork })]
    [InlineData(ComplaintActorKind.AssignedOfficer, ComplaintStatus.InProgress, new[] { ComplaintAction.PostProgress, ComplaintAction.Resolve })]
    [InlineData(ComplaintActorKind.Owner, ComplaintStatus.Resolved, new[] { ComplaintAction.Confirm, ComplaintAction.Reopen, ComplaintAction.SoftDelete })]
    [InlineData(ComplaintActorKind.Owner, ComplaintStatus.Closed, new[] { ComplaintAction.SoftDelete })]
    public void Available_matches_prd_section_8_4(
        ComplaintActorKind actor,
        ComplaintStatus status,
        ComplaintAction[] expected)
    {
        Assert.Equal(expected, ComplaintStateMachine.Available(actor, status, isDeleted: false));
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void Available_when_deleted_only_owner_restore()
    {
        foreach (var actor in _allActors)
        {
            var available = ComplaintStateMachine.Available(
                actor,
                ComplaintStatus.Assigned,
                isDeleted: true);
            if (actor == ComplaintActorKind.Owner)
            {
                Assert.Equal([ComplaintAction.Restore], available);
            }
            else
            {
                Assert.Empty(available);
            }
        }
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    [Trait("Req", "BR-LIF-15")]
    public void Progress_does_not_touch_updated_at()
    {
        var complaint = Complaint.CreateForLifecycleTests(ComplaintStatus.InProgress);
        var before = complaint.UpdatedAt;
        var transition = complaint.PostProgress(DateTime.UnixEpoch.AddDays(1));
        Assert.False(transition.TouchUpdatedAt);
        Assert.Equal(before, complaint.UpdatedAt);
        Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void Assign_from_reported_sets_officer_and_status()
    {
        var complaint = Complaint.CreateForLifecycleTests(ComplaintStatus.Reported);
        var now = DateTime.UnixEpoch.AddHours(1);
        var transition = complaint.Assign(departmentId: 2, officerId: 99, now);
        Assert.Equal(ComplaintEventCode.Assigned, transition.EventCode);
        Assert.Equal(ComplaintStatus.Assigned, complaint.Status);
        Assert.Equal(2, complaint.DepartmentId);
        Assert.Equal(99, complaint.AssignedOfficerId);
        Assert.Equal(now, complaint.UpdatedAt);
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void Reopen_clears_resolved_at()
    {
        var complaint = Complaint.CreateForLifecycleTests(ComplaintStatus.Resolved);
        Assert.NotNull(complaint.ResolvedAt);
        complaint.Reopen(DateTime.UnixEpoch.AddDays(2));
        Assert.Equal(ComplaintStatus.InProgress, complaint.Status);
        Assert.Null(complaint.ResolvedAt);
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void SoftDelete_then_restore_round_trip()
    {
        var complaint = Complaint.CreateForLifecycleTests(ComplaintStatus.Reported);
        var deletedAt = DateTime.UnixEpoch.AddDays(1);
        complaint.SoftDelete(deletedAt);
        Assert.True(complaint.IsDeleted);
        Assert.Equal(deletedAt, complaint.DeletedAt);

        complaint.Restore(DateTime.UnixEpoch.AddDays(2));
        Assert.False(complaint.IsDeleted);
        Assert.Null(complaint.DeletedAt);
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void EventWriter_assign_sets_subject_and_user_note()
    {
        var transition = ComplaintStateMachine.Require(ComplaintAction.Assign, ComplaintStatus.Reported);
        var evt = ComplaintEventWriter.Create(
            complaintId: 7,
            transition,
            actorUserId: 3,
            utcNow: DateTime.UnixEpoch,
            userNote: "  Please handle  ",
            subjectName: "Officer One");
        Assert.Equal(ComplaintEventCode.Assigned, evt.EventCode);
        Assert.Equal(NoteKind.User, evt.NoteKind);
        Assert.Equal("Please handle", evt.Note);
        Assert.Equal("Officer One", evt.SubjectName);
        Assert.Equal(ComplaintStatus.Reported, evt.FromStatus);
        Assert.Equal(ComplaintStatus.Assigned, evt.ToStatus);
    }

    [Fact]
    [Trait("Req", "IMP-102")]
    public void EventWriter_system_notes_for_delete()
    {
        var transition = ComplaintStateMachine.Require(ComplaintAction.SoftDelete, ComplaintStatus.Closed);
        var evt = ComplaintEventWriter.Create(5, transition, actorUserId: 1, DateTime.UnixEpoch);
        Assert.Equal(NoteKind.System, evt.NoteKind);
        Assert.Equal(ComplaintEventWriter.DeletedNote, evt.Note);
        Assert.Null(evt.SubjectName);
        Assert.Equal(ComplaintStatus.Closed, evt.FromStatus);
        Assert.Equal(ComplaintStatus.Closed, evt.ToStatus);
    }
}
