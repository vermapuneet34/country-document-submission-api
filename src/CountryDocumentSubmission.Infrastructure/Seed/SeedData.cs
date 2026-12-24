using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Infrastructure.Seed;

public static class SeedIds
{
    public static readonly Guid AlderwynCountryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid BrindaraCountryId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly Guid AlderwynEditorId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    public static readonly Guid AlderwynReviewerMayaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    public static readonly Guid AlderwynReviewerJonasId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");
    public static readonly Guid BrindaraEditorId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    public static readonly Guid BrindaraReviewerLenaId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
}

public static class SeedData
{
    public static async Task EnsureSeededAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.CountrySet.AnyAsync(cancellationToken))
        {
            return;
        }

        db.CountrySet.AddRange(
            new Country { Id = SeedIds.AlderwynCountryId, Code = "ALD", Name = "Republic of Alderwyn" },
            new Country { Id = SeedIds.BrindaraCountryId, Code = "BRI", Name = "Kingdom of Brindara" });

        db.UserSet.AddRange(
            User(SeedIds.AlderwynEditorId, "editor.alderwyn", "Amira Chen", "amira.chen@alderwyn.example", UserRole.CountryEditor, SeedIds.AlderwynCountryId),
            User(SeedIds.AlderwynReviewerMayaId, "reviewer.alderwyn.maya", "Maya Okonkwo", "maya.okonkwo@alderwyn.example", UserRole.CountryReviewer, SeedIds.AlderwynCountryId),
            User(SeedIds.AlderwynReviewerJonasId, "reviewer.alderwyn.jonas", "Jonas Berg", "jonas.berg@alderwyn.example", UserRole.CountryReviewer, SeedIds.AlderwynCountryId),
            User(SeedIds.BrindaraEditorId, "editor.brindara", "Priya Shah", "priya.shah@brindara.example", UserRole.CountryEditor, SeedIds.BrindaraCountryId),
            User(SeedIds.BrindaraReviewerLenaId, "reviewer.brindara.lena", "Lena Costa", "lena.costa@brindara.example", UserRole.CountryReviewer, SeedIds.BrindaraCountryId));

        await db.SaveChangesAsync(cancellationToken);
    }

    private static AppUser User(Guid id, string userName, string displayName, string email, UserRole role, Guid countryId)
    {
        return new AppUser
        {
            Id = id,
            UserName = userName,
            DisplayName = displayName,
            Email = email,
            Role = role,
            CountryId = countryId
        };
    }
}
