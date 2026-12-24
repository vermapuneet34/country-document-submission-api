using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

public class AuditEntry
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public Guid ActorUserId { get; set; }
    public AuditAction Action { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }

    public Submission Submission { get; set; } = null!;
    public AppUser Actor { get; set; } = null!;
}
