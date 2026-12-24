using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Tests;

public sealed class SubmissionDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public Guid CountryId { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public SubmissionStatus Status { get; set; }
    public WorkflowStep CurrentStep { get; set; }
    public Guid? AssignedReviewerId { get; set; }
    public Guid? ApprovedSnapshotId { get; set; }
    public string? DistributionRecipientName { get; set; }
    public WorkingDocumentDto? WorkingDocument { get; set; }
    public List<SnapshotDto> Snapshots { get; set; } = [];
}

public sealed class WorkingDocumentDto
{
    public string FileName { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
}

public sealed class SnapshotDto
{
    public Guid Id { get; set; }
    public int Version { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public bool IsApprovedSnapshot { get; set; }
    public string? ReturnComment { get; set; }
}

public sealed class AuditDto
{
    public Guid ActorUserId { get; set; }
    public string ActorUserName { get; set; } = string.Empty;
    public AuditAction Action { get; set; }
    public string Details { get; set; } = string.Empty;
}

public sealed class UserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public Guid CountryId { get; set; }
}

public sealed class ProblemDto
{
    public string? Detail { get; set; }
    public int Status { get; set; }
}
