namespace CountryDocumentSubmission.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
