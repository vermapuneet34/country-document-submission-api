using System.Security.Cryptography;
using CountryDocumentSubmission.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace CountryDocumentSubmission.Infrastructure.Storage;

public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";
    public string RootPath { get; set; } = "storage";
}

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
    {
        _rootPath = Path.GetFullPath(options.Value.RootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public Task<StoredFile> SaveWorkingDocumentAsync(Guid submissionId, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        var storageKey = Path.Combine("working", submissionId.ToString("N"), $"{Guid.NewGuid():N}_{Sanitize(fileName)}");
        return SaveAsync(storageKey, content, cancellationToken);
    }

    public Task<StoredFile> SaveSnapshotAsync(Guid submissionId, Guid snapshotId, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        var storageKey = Path.Combine("snapshots", submissionId.ToString("N"), $"{snapshotId:N}_{Sanitize(fileName)}");
        return SaveAsync(storageKey, content, cancellationToken);
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = Resolve(storageKey);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The stored document could not be found.", path);
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public async Task<byte[]> ReadAllBytesAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var path = Resolve(storageKey);
        return await File.ReadAllBytesAsync(path, cancellationToken);
    }

    private async Task<StoredFile> SaveAsync(string storageKey, Stream content, CancellationToken cancellationToken)
    {
        var path = Resolve(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
        {
            hasher.AppendData(buffer, 0, read);
            await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            total += read;
        }

        var hash = Convert.ToHexString(hasher.GetHashAndReset());
        return new StoredFile(storageKey.Replace('\\', '/'), hash, total);
    }

    private string Resolve(string storageKey)
    {
        var combined = Path.GetFullPath(Path.Combine(_rootPath, storageKey.Replace('/', Path.DirectorySeparatorChar)));
        if (!combined.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid storage key.");
        }

        return combined;
    }

    private static string Sanitize(string fileName)
    {
        var name = Path.GetFileName(fileName);
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return string.IsNullOrWhiteSpace(name) ? "document.bin" : name;
    }
}
