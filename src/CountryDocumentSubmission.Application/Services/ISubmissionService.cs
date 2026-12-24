using CountryDocumentSubmission.Application.Contracts;

namespace CountryDocumentSubmission.Application.Services;

public interface ISubmissionService
{
    Task<CurrentUserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSummaryResponse>> GetEligibleReviewersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubmissionResponse>> ListSubmissionsAsync(CancellationToken cancellationToken = default);
    Task<SubmissionResponse> GetSubmissionAsync(Guid submissionId, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> CreateSubmissionAsync(CreateSubmissionRequest request, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> UploadDocumentAsync(Guid submissionId, string fileName, string contentType, Stream content, long sizeBytes, CancellationToken cancellationToken = default);
    Task<(Stream Content, string FileName, string ContentType)> DownloadWorkingDocumentAsync(Guid submissionId, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> AssignReviewerAsync(Guid submissionId, AssignReviewerRequest request, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> SubmitDecisionAsync(Guid submissionId, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> ApproveAsync(Guid submissionId, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> ReturnAsync(Guid submissionId, ReturnSubmissionRequest request, CancellationToken cancellationToken = default);
    Task<SubmissionResponse> CompleteDistributionAsync(Guid submissionId, CompleteDistributionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SnapshotResponse>> ListSnapshotsAsync(Guid submissionId, CancellationToken cancellationToken = default);
    Task<(Stream Content, string FileName, string ContentType)> DownloadSnapshotAsync(Guid submissionId, Guid snapshotId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEntryResponse>> GetAuditTrailAsync(Guid submissionId, CancellationToken cancellationToken = default);
}
