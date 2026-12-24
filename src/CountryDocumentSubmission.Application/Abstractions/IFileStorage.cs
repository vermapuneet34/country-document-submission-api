namespace CountryDocumentSubmission.Application.Abstractions;

public interface IFileStorage
{
    Task<StoredFile> SaveWorkingDocumentAsync(Guid submissionId, string fileName, Stream content, CancellationToken cancellationToken = default);
    Task<StoredFile> SaveSnapshotAsync(Guid submissionId, Guid snapshotId, string fileName, Stream content, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
    Task<byte[]> ReadAllBytesAsync(string storageKey, CancellationToken cancellationToken = default);
}

public sealed record StoredFile(string StorageKey, string Sha256, long SizeBytes);
