using CountryDocumentSubmission.Domain.Entities;

namespace CountryDocumentSubmission.Application.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    AppUser User { get; }
}
