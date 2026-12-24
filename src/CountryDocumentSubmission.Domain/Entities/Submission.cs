using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Domain.Entities;

public class Submission
{
    public Guid Id { get; set; }
    public Guid CountryId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public SubmissionStatus Status { get; set; }
    public WorkflowStep CurrentStep { get; set; }
    public Guid? AssignedReviewerId { get; set; }
    public Guid? ApprovedSnapshotId { get; set; }
    public string? DistributionRecipientName { get; set; }
    public string? DistributionRecipientEmail { get; set; }
    public DateTimeOffset? DistributedAt { get; set; }
    public Guid? DistributedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public string? WorkingFileName { get; set; }
    public string? WorkingContentType { get; set; }
    public string? WorkingStorageKey { get; set; }
    public string? WorkingSha256 { get; set; }
    public long? WorkingSizeBytes { get; set; }
    public DateTimeOffset? WorkingUploadedAt { get; set; }
    public Guid? WorkingUploadedByUserId { get; set; }

    public Country Country { get; set; } = null!;
    public AppUser CreatedBy { get; set; } = null!;
    public AppUser? AssignedReviewer { get; set; }
    public ICollection<DocumentSnapshot> Snapshots { get; set; } = new List<DocumentSnapshot>();
    public ICollection<AuditEntry> AuditEntries { get; set; } = new List<AuditEntry>();

    public bool HasWorkingDocument =>
        !string.IsNullOrWhiteSpace(WorkingStorageKey) &&
        !string.IsNullOrWhiteSpace(WorkingFileName);

    public static Submission Create(Guid countryId, Guid editorId, string title, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new WorkflowException("A submission title is required.");
        }

        return new Submission
        {
            Id = Guid.NewGuid(),
            CountryId = countryId,
            CreatedByUserId = editorId,
            Title = title.Trim(),
            Status = SubmissionStatus.Draft,
            CurrentStep = WorkflowStep.CountryDecision,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ReplaceWorkingDocument(WorkingDocument document, DateTimeOffset now)
    {
        EnsureDecisionStepEditable();

        WorkingFileName = document.FileName;
        WorkingContentType = document.ContentType;
        WorkingStorageKey = document.StorageKey;
        WorkingSha256 = document.Sha256;
        WorkingSizeBytes = document.SizeBytes;
        WorkingUploadedAt = document.UploadedAt;
        WorkingUploadedByUserId = document.UploadedByUserId;
        UpdatedAt = now;
    }

    public void AssignReviewer(Guid reviewerId, DateTimeOffset now)
    {
        EnsureDecisionStepEditable();
        AssignedReviewerId = reviewerId;
        UpdatedAt = now;
    }

    public DocumentSnapshot SubmitDecisionStep(Guid editorId, DateTimeOffset now)
    {
        EnsureDecisionStepEditable();

        if (!HasWorkingDocument)
        {
            throw new WorkflowException("A document must be uploaded before the country decision step can be submitted.");
        }

        if (AssignedReviewerId is null)
        {
            throw new WorkflowException("An eligible country reviewer must be assigned before the country decision step can be submitted.");
        }

        var snapshot = new DocumentSnapshot
        {
            Id = Guid.NewGuid(),
            SubmissionId = Id,
            Version = Snapshots.Count + 1,
            FileName = WorkingFileName!,
            ContentType = WorkingContentType!,
            StorageKey = string.Empty,
            Sha256 = WorkingSha256!,
            SizeBytes = WorkingSizeBytes ?? 0,
            CreatedAt = now,
            CreatedByUserId = editorId,
            AssignedReviewerId = AssignedReviewerId.Value,
            IsApprovedSnapshot = false
        };

        Snapshots.Add(snapshot);
        Status = SubmissionStatus.PendingReview;
        CurrentStep = WorkflowStep.CountryDecision;
        UpdatedAt = now;
        return snapshot;
    }

    public void Approve(Guid reviewerId, DateTimeOffset now)
    {
        EnsurePendingReview();
        EnsureAssignedReviewer(reviewerId);

        var snapshot = GetCurrentSnapshot();
        snapshot.IsApprovedSnapshot = true;
        snapshot.ReviewedAt = now;
        snapshot.ReviewedByUserId = reviewerId;
        snapshot.ReturnComment = null;

        ApprovedSnapshotId = snapshot.Id;
        Status = SubmissionStatus.Approved;
        CurrentStep = WorkflowStep.CountryDistribution;
        UpdatedAt = now;
    }

    public void ReturnForRevision(Guid reviewerId, string comment, DateTimeOffset now)
    {
        EnsurePendingReview();
        EnsureAssignedReviewer(reviewerId);

        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new WorkflowException("A return comment is required when sending a submission back for revision.");
        }

        var snapshot = GetCurrentSnapshot();
        snapshot.IsApprovedSnapshot = false;
        snapshot.ReviewedAt = now;
        snapshot.ReviewedByUserId = reviewerId;
        snapshot.ReturnComment = comment.Trim();

        Status = SubmissionStatus.Returned;
        CurrentStep = WorkflowStep.CountryDecision;
        UpdatedAt = now;
    }

    public void CompleteDistribution(Guid editorId, string recipientName, string? recipientEmail, DateTimeOffset now)
    {
        if (Status != SubmissionStatus.Approved || CurrentStep != WorkflowStep.CountryDistribution)
        {
            throw new WorkflowException("Country distribution can be completed only after the country decision step is approved.");
        }

        if (string.IsNullOrWhiteSpace(recipientName))
        {
            throw new WorkflowException("A distribution recipient name is required.");
        }

        DistributionRecipientName = recipientName.Trim();
        DistributionRecipientEmail = string.IsNullOrWhiteSpace(recipientEmail) ? null : recipientEmail.Trim();
        DistributedAt = now;
        DistributedByUserId = editorId;
        Status = SubmissionStatus.Distributed;
        UpdatedAt = now;
    }

    public DocumentSnapshot GetCurrentSnapshot()
    {
        var snapshot = Snapshots.OrderByDescending(s => s.Version).FirstOrDefault();
        if (snapshot is null)
        {
            throw new WorkflowException("No decision-step snapshot exists for this submission.");
        }

        return snapshot;
    }

    private void EnsureDecisionStepEditable()
    {
        if (CurrentStep != WorkflowStep.CountryDecision ||
            (Status != SubmissionStatus.Draft && Status != SubmissionStatus.Returned))
        {
            throw new WorkflowException("The country decision step can be edited only while the submission is in Draft or Returned status.");
        }
    }

    private void EnsurePendingReview()
    {
        if (Status != SubmissionStatus.PendingReview || CurrentStep != WorkflowStep.CountryDecision)
        {
            throw new WorkflowException("Only a submission waiting on the country decision step can be approved or returned.");
        }
    }

    private void EnsureAssignedReviewer(Guid reviewerId)
    {
        if (AssignedReviewerId != reviewerId)
        {
            throw new ForbiddenException("Only the assigned country reviewer may approve or return this submission.");
        }
    }
}
