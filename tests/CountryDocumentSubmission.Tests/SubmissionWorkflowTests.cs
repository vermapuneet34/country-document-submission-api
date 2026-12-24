using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Tests;

public sealed class SubmissionWorkflowTests
{
    [Fact]
    public void Workflow_steps_are_fixed_and_ordered()
    {
        var submission = Submission.Create(Guid.NewGuid(), Guid.NewGuid(), "Fixed steps", DateTimeOffset.UtcNow);
        Assert.Equal(WorkflowStep.CountryDecision, submission.CurrentStep);
        Assert.Equal(SubmissionStatus.Draft, submission.Status);

        Assert.Throws<WorkflowException>(() =>
            submission.CompleteDistribution(Guid.NewGuid(), "Desk", null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Approval_keeps_the_submitted_snapshot()
    {
        var editorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var submission = Submission.Create(Guid.NewGuid(), editorId, "Snapshot", now);
        submission.ReplaceWorkingDocument(Document("v1.pdf"), now);
        submission.AssignReviewer(reviewerId, now);
        var snapshot = submission.SubmitDecisionStep(editorId, now);

        submission.Approve(reviewerId, now);

        Assert.Equal(snapshot.Id, submission.ApprovedSnapshotId);
        Assert.True(snapshot.IsApprovedSnapshot);
        Assert.Equal(WorkflowStep.CountryDistribution, submission.CurrentStep);
    }

    [Fact]
    public void Unassigned_reviewer_cannot_approve()
    {
        var editorId = Guid.NewGuid();
        var assigned = Guid.NewGuid();
        var other = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var submission = Submission.Create(Guid.NewGuid(), editorId, "Assignment", now);
        submission.ReplaceWorkingDocument(Document("v1.pdf"), now);
        submission.AssignReviewer(assigned, now);
        submission.SubmitDecisionStep(editorId, now);

        Assert.Throws<ForbiddenException>(() => submission.Approve(other, now));
    }

    private static WorkingDocument Document(string fileName) => new()
    {
        FileName = fileName,
        ContentType = "application/pdf",
        StorageKey = "working/demo",
        Sha256 = "ABC",
        SizeBytes = 12,
        UploadedAt = DateTimeOffset.UtcNow,
        UploadedByUserId = Guid.NewGuid()
    };
}
