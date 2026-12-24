using CountryDocumentSubmission.Domain.Entities;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface IAppDbContext
{
    IQueryable<Country> Countries { get; }
    IQueryable<AppUser> Users { get; }
    IQueryable<Submission> Submissions { get; }
    IQueryable<DocumentSnapshot> Snapshots { get; }
    IQueryable<AuditEntry> AuditEntries { get; }

    void AddSubmission(Submission submission);
    void AddSnapshot(DocumentSnapshot snapshot);
    void AddAuditEntry(AuditEntry auditEntry);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
