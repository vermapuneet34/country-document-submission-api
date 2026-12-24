namespace CountryDocumentSubmission.Domain.Entities;

public class Country
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
