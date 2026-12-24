namespace CountryDocumentSubmission.Domain.Entities;

public class DocumentSnapshot
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public int Version { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid AssignedReviewerId { get; set; }
    public bool IsApprovedSnapshot { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public string? ReturnComment { get; set; }

    public Submission Submission { get; set; } = null!;
}
