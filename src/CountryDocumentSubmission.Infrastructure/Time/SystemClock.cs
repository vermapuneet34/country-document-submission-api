using CountryDocumentSubmission.Application.Abstractions;

namespace CountryDocumentSubmission.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
