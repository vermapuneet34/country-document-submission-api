using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Application.Contracts;

public sealed record CurrentUserResponse(
    Guid Id,
    string UserName,
    string DisplayName,
    string Email,
    UserRole Role,
    Guid CountryId,
    string CountryCode,
    string CountryName);

public sealed record UserSummaryResponse(
    Guid Id,
    string UserName,
    string DisplayName,
    string Email,
    UserRole Role,
    Guid CountryId);

public sealed record CreateSubmissionRequest(string Title);

public sealed record AssignReviewerRequest(Guid ReviewerId);

public sealed record ReturnSubmissionRequest(string Comment);

public sealed record CompleteDistributionRequest(string RecipientName, string? RecipientEmail);

public sealed record WorkingDocumentResponse(
    string FileName,
    string ContentType,
    string Sha256,
    long SizeBytes,
    DateTimeOffset UploadedAt,
    Guid UploadedByUserId);

public sealed record SnapshotResponse(
    Guid Id,
    int Version,
    string FileName,
    string ContentType,
    string Sha256,
    long SizeBytes,
    DateTimeOffset CreatedAt,
    Guid CreatedByUserId,
    Guid AssignedReviewerId,
    bool IsApprovedSnapshot,
    DateTimeOffset? ReviewedAt,
    Guid? ReviewedByUserId,
    string? ReturnComment);

public sealed record SubmissionResponse(
    Guid Id,
    string Title,
    Guid CountryId,
    string CountryCode,
    Guid CreatedByUserId,
    SubmissionStatus Status,
    WorkflowStep CurrentStep,
    Guid? AssignedReviewerId,
    string? AssignedReviewerName,
    Guid? ApprovedSnapshotId,
    string? DistributionRecipientName,
    string? DistributionRecipientEmail,
    DateTimeOffset? DistributedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    WorkingDocumentResponse? WorkingDocument,
    IReadOnlyList<SnapshotResponse> Snapshots);

public sealed record AuditEntryResponse(
    Guid Id,
    Guid SubmissionId,
    Guid ActorUserId,
    string ActorUserName,
    string ActorDisplayName,
    AuditAction Action,
    string Details,
    DateTimeOffset OccurredAt);
