using CountryDocumentSubmission.Domain.Enums;

namespace CountryDocumentSubmission.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public Guid CountryId { get; set; }

    public Country Country { get; set; } = null!;
}
