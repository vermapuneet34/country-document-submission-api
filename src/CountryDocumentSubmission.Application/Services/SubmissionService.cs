using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Contracts;
using CountryDocumentSubmission.Application.Options;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Application.Services;

public sealed class SubmissionService : ISubmissionService
{
    private readonly IAppDbContext _db;
    private readonly IFileStorage _fileStorage;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly DocumentUploadOptions _uploadOptions;

    public SubmissionService(
        IAppDbContext db,
        IFileStorage fileStorage,
        ICurrentUser currentUser,
        IClock clock,
        DocumentUploadOptions uploadOptions)
    {
        _db = db;
        _fileStorage = fileStorage;
        _currentUser = currentUser;
        _clock = clock;
        _uploadOptions = uploadOptions;
    }

    public Task<CurrentUserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var user = RequireUser();
        return Task.FromResult(new CurrentUserResponse(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            user.Role,
            user.CountryId,
            user.Country.Code,
            user.Country.Name));
    }

    public Task<IReadOnlyList<UserSummaryResponse>> GetEligibleReviewersAsync(CancellationToken cancellationToken = default)
    {
        var user = RequireEditor();
        var reviewers = _db.Users
            .Where(u => u.CountryId == user.CountryId && u.Role == UserRole.CountryReviewer)
            .OrderBy(u => u.DisplayName)
            .Select(u => new UserSummaryResponse(u.Id, u.UserName, u.DisplayName, u.Email, u.Role, u.CountryId))
            .ToList();

        return Task.FromResult<IReadOnlyList<UserSummaryResponse>>(reviewers);
    }

    public Task<IReadOnlyList<SubmissionResponse>> ListSubmissionsAsync(CancellationToken cancellationToken = default)
    {
        var user = RequireUser();
        var submissions = LoadSubmissionGraph()
            .Where(s => s.CountryId == user.CountryId)
            .ToList()
            .OrderByDescending(s => s.UpdatedAt)
            .Select(MapSubmission)
            .ToList();

        return Task.FromResult<IReadOnlyList<SubmissionResponse>>(submissions);
    }

    public Task<SubmissionResponse> GetSubmissionAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        var submission = LoadCountryScopedSubmission(submissionId);
        return Task.FromResult(MapSubmission(submission));
    }

    public async Task<SubmissionResponse> CreateSubmissionAsync(CreateSubmissionRequest request, CancellationToken cancellationToken = default)
    {
        var editor = RequireEditor();
        var now = _clock.UtcNow;
        var submission = Submission.Create(editor.CountryId, editor.Id, request.Title, now);

        _db.AddSubmission(submission);
        AddAudit(submission, editor.Id, AuditAction.SubmissionCreated, $"Submission '{submission.Title}' created.", now);
        await _db.SaveChangesAsync(cancellationToken);

        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<SubmissionResponse> UploadDocumentAsync(
        Guid submissionId,
        string fileName,
        string contentType,
        Stream content,
        long sizeBytes,
        CancellationToken cancellationToken = default)
    {
        var editor = RequireEditor();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(editor, submission);

        ValidateUpload(fileName, contentType, sizeBytes);

        var stored = await _fileStorage.SaveWorkingDocumentAsync(submission.Id, fileName, content, cancellationToken);
        var now = _clock.UtcNow;
        var isRevision = submission.HasWorkingDocument || submission.Status == SubmissionStatus.Returned;

        submission.ReplaceWorkingDocument(new WorkingDocument
        {
            FileName = Path.GetFileName(fileName),
            ContentType = NormalizeContentType(fileName, contentType),
            StorageKey = stored.StorageKey,
            Sha256 = stored.Sha256,
            SizeBytes = stored.SizeBytes,
            UploadedAt = now,
            UploadedByUserId = editor.Id
        }, now);

        AddAudit(
            submission,
            editor.Id,
            isRevision ? AuditAction.DocumentRevised : AuditAction.DocumentUploaded,
            $"Working document '{submission.WorkingFileName}' stored with hash {stored.Sha256}.",
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<(Stream Content, string FileName, string ContentType)> DownloadWorkingDocumentAsync(
        Guid submissionId,
        CancellationToken cancellationToken = default)
    {
        var submission = LoadCountryScopedSubmission(submissionId);
        if (!submission.HasWorkingDocument)
        {
            throw new NotFoundException("No working document is available for this submission.");
        }

        var stream = await _fileStorage.OpenReadAsync(submission.WorkingStorageKey!, cancellationToken);
        return (stream, submission.WorkingFileName!, submission.WorkingContentType!);
    }

    public async Task<SubmissionResponse> AssignReviewerAsync(
        Guid submissionId,
        AssignReviewerRequest request,
        CancellationToken cancellationToken = default)
    {
        var editor = RequireEditor();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(editor, submission);

        var reviewer = _db.Users.FirstOrDefault(u => u.Id == request.ReviewerId)
            ?? throw new NotFoundException("The selected reviewer was not found.");

        if (reviewer.Role != UserRole.CountryReviewer || reviewer.CountryId != submission.CountryId)
        {
            throw new ForbiddenException("Only a Country Reviewer authorized for the submission country may be assigned.");
        }

        var now = _clock.UtcNow;
        submission.AssignReviewer(reviewer.Id, now);
        AddAudit(submission, editor.Id, AuditAction.ReviewerAssigned, $"Assigned reviewer {reviewer.UserName}.", now);
        await _db.SaveChangesAsync(cancellationToken);

        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<SubmissionResponse> SubmitDecisionAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        var editor = RequireEditor();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(editor, submission);

        var now = _clock.UtcNow;
        var snapshot = submission.SubmitDecisionStep(editor.Id, now);

        var workingBytes = await _fileStorage.ReadAllBytesAsync(submission.WorkingStorageKey!, cancellationToken);
        await using var snapshotStream = new MemoryStream(workingBytes);
        var stored = await _fileStorage.SaveSnapshotAsync(submission.Id, snapshot.Id, snapshot.FileName, snapshotStream, cancellationToken);
        snapshot.StorageKey = stored.StorageKey;
        snapshot.Sha256 = stored.Sha256;
        snapshot.SizeBytes = stored.SizeBytes;
        _db.AddSnapshot(snapshot);

        AddAudit(
            submission,
            editor.Id,
            AuditAction.DecisionStepSubmitted,
            $"Country decision step submitted as snapshot version {snapshot.Version} ({snapshot.Sha256}).",
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<SubmissionResponse> ApproveAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        var reviewer = RequireReviewer();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(reviewer, submission);

        var now = _clock.UtcNow;
        submission.Approve(reviewer.Id, now);
        AddAudit(
            submission,
            reviewer.Id,
            AuditAction.DecisionApproved,
            $"Approved snapshot version {submission.GetCurrentSnapshot().Version}.",
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<SubmissionResponse> ReturnAsync(
        Guid submissionId,
        ReturnSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var reviewer = RequireReviewer();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(reviewer, submission);

        var now = _clock.UtcNow;
        submission.ReturnForRevision(reviewer.Id, request.Comment, now);
        AddAudit(
            submission,
            reviewer.Id,
            AuditAction.DecisionReturned,
            $"Returned snapshot version {submission.GetCurrentSnapshot().Version}: {request.Comment.Trim()}",
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public async Task<SubmissionResponse> CompleteDistributionAsync(
        Guid submissionId,
        CompleteDistributionRequest request,
        CancellationToken cancellationToken = default)
    {
        var editor = RequireEditor();
        var submission = LoadCountryScopedSubmission(submissionId);
        EnsureSameCountry(editor, submission);

        var now = _clock.UtcNow;
        submission.CompleteDistribution(editor.Id, request.RecipientName, request.RecipientEmail, now);
        AddAudit(
            submission,
            editor.Id,
            AuditAction.DistributionCompleted,
            $"Country distribution recorded for recipient '{submission.DistributionRecipientName}'.",
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return MapSubmission(LoadCountryScopedSubmission(submission.Id));
    }

    public Task<IReadOnlyList<SnapshotResponse>> ListSnapshotsAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        var submission = LoadCountryScopedSubmission(submissionId);
        var snapshots = submission.Snapshots
            .OrderBy(s => s.Version)
            .Select(MapSnapshot)
            .ToList();

        return Task.FromResult<IReadOnlyList<SnapshotResponse>>(snapshots);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> DownloadSnapshotAsync(
        Guid submissionId,
        Guid snapshotId,
        CancellationToken cancellationToken = default)
    {
        var submission = LoadCountryScopedSubmission(submissionId);
        var snapshot = submission.Snapshots.FirstOrDefault(s => s.Id == snapshotId)
            ?? throw new NotFoundException("The requested document snapshot was not found.");

        var stream = await _fileStorage.OpenReadAsync(snapshot.StorageKey, cancellationToken);
        return (stream, snapshot.FileName, snapshot.ContentType);
    }

    public Task<IReadOnlyList<AuditEntryResponse>> GetAuditTrailAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        var submission = LoadCountryScopedSubmission(submissionId);
        var entries = _db.AuditEntries
            .Where(a => a.SubmissionId == submission.Id)
            .ToList()
            .OrderBy(a => a.OccurredAt)
            .Select(a =>
            {
                var actor = _db.Users.First(u => u.Id == a.ActorUserId);
                return new AuditEntryResponse(
                    a.Id,
                    a.SubmissionId,
                    a.ActorUserId,
                    actor.UserName,
                    actor.DisplayName,
                    a.Action,
                    a.Details,
                    a.OccurredAt);
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<AuditEntryResponse>>(entries);
    }

    private IQueryable<Submission> LoadSubmissionGraph()
    {
        return _db.Submissions;
    }

    private Submission LoadCountryScopedSubmission(Guid submissionId)
    {
        var user = RequireUser();
        var submission = _db.Submissions.FirstOrDefault(s => s.Id == submissionId)
            ?? throw new NotFoundException("The submission was not found.");

        if (submission.CountryId != user.CountryId)
        {
            throw new ForbiddenException("Access is scoped to the caller's country.");
        }

        return submission;
    }

    private AppUser RequireUser()
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return _currentUser.User;
    }

    private AppUser RequireEditor()
    {
        var user = RequireUser();
        if (user.Role != UserRole.CountryEditor)
        {
            throw new ForbiddenException("Only Country Editors may perform this action.");
        }

        return user;
    }

    private AppUser RequireReviewer()
    {
        var user = RequireUser();
        if (user.Role != UserRole.CountryReviewer)
        {
            throw new ForbiddenException("Only Country Reviewers may perform this action.");
        }

        return user;
    }

    private static void EnsureSameCountry(AppUser user, Submission submission)
    {
        if (user.CountryId != submission.CountryId)
        {
            throw new ForbiddenException("Access is scoped to the caller's country.");
        }
    }

    private void ValidateUpload(string fileName, string contentType, long sizeBytes)
    {
        if (sizeBytes <= 0)
        {
            throw new WorkflowException("The uploaded document is empty.");
        }

        if (sizeBytes > _uploadOptions.MaxFileSizeBytes)
        {
            throw new WorkflowException($"The uploaded document exceeds the {_uploadOptions.MaxFileSizeBytes} byte limit.");
        }

        var extension = Path.GetExtension(fileName);
        var extensionAllowed = _uploadOptions.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
        var contentTypeAllowed = _uploadOptions.AllowedContentTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase)
            || string.Equals(contentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase);

        if (!extensionAllowed || !contentTypeAllowed)
        {
            throw new WorkflowException("Only PDF and DOCX documents are accepted.");
        }
    }

    private static string NormalizeContentType(string fileName, string contentType)
    {
        if (!string.Equals(contentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return contentType;
        }

        return Path.GetExtension(fileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            ? "application/pdf"
            : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    }

    private void AddAudit(Submission submission, Guid actorUserId, AuditAction action, string details, DateTimeOffset occurredAt)
    {
        _db.AddAuditEntry(new AuditEntry
        {
            Id = Guid.NewGuid(),
            SubmissionId = submission.Id,
            ActorUserId = actorUserId,
            Action = action,
            Details = details,
            OccurredAt = occurredAt
        });
    }

    private static SubmissionResponse MapSubmission(Submission submission)
    {
        WorkingDocumentResponse? working = null;
        if (submission.HasWorkingDocument)
        {
            working = new WorkingDocumentResponse(
                submission.WorkingFileName!,
                submission.WorkingContentType!,
                submission.WorkingSha256!,
                submission.WorkingSizeBytes ?? 0,
                submission.WorkingUploadedAt ?? submission.UpdatedAt,
                submission.WorkingUploadedByUserId ?? submission.CreatedByUserId);
        }

        return new SubmissionResponse(
            submission.Id,
            submission.Title,
            submission.CountryId,
            submission.Country.Code,
            submission.CreatedByUserId,
            submission.Status,
            submission.CurrentStep,
            submission.AssignedReviewerId,
            submission.AssignedReviewer?.DisplayName,
            submission.ApprovedSnapshotId,
            submission.DistributionRecipientName,
            submission.DistributionRecipientEmail,
            submission.DistributedAt,
            submission.CreatedAt,
            submission.UpdatedAt,
            working,
            submission.Snapshots.OrderBy(s => s.Version).Select(MapSnapshot).ToList());
    }

    private static SnapshotResponse MapSnapshot(DocumentSnapshot snapshot)
    {
        return new SnapshotResponse(
            snapshot.Id,
            snapshot.Version,
            snapshot.FileName,
            snapshot.ContentType,
            snapshot.Sha256,
            snapshot.SizeBytes,
            snapshot.CreatedAt,
            snapshot.CreatedByUserId,
            snapshot.AssignedReviewerId,
            snapshot.IsApprovedSnapshot,
            snapshot.ReviewedAt,
            snapshot.ReviewedByUserId,
            snapshot.ReturnComment);
    }
}
