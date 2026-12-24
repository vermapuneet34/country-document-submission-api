using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CountryDocumentSubmission.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Country> CountrySet => Set<Country>();
    public DbSet<AppUser> UserSet => Set<AppUser>();
    public DbSet<Submission> SubmissionSet => Set<Submission>();
    public DbSet<DocumentSnapshot> SnapshotSet => Set<DocumentSnapshot>();
    public DbSet<AuditEntry> AuditEntrySet => Set<AuditEntry>();

    public IQueryable<Country> Countries => CountrySet;
    public IQueryable<AppUser> Users => UserSet.Include(u => u.Country);
    public IQueryable<Submission> Submissions => SubmissionSet
        .Include(s => s.Country)
        .Include(s => s.CreatedBy)
        .Include(s => s.AssignedReviewer)
        .Include(s => s.Snapshots);
    public IQueryable<DocumentSnapshot> Snapshots => SnapshotSet;
    public IQueryable<AuditEntry> AuditEntries => AuditEntrySet;

    public void AddSubmission(Submission submission) => SubmissionSet.Add(submission);
    public void AddSnapshot(DocumentSnapshot snapshot) => SnapshotSet.Add(snapshot);
    public void AddAuditEntry(AuditEntry auditEntry) => AuditEntrySet.Add(auditEntry);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(8).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => x.UserName).IsUnique();
            entity.Property(x => x.UserName).HasMaxLength(64).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.HasOne(x => x.Country)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Submission>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.WorkingFileName).HasMaxLength(260);
            entity.Property(x => x.WorkingContentType).HasMaxLength(128);
            entity.Property(x => x.WorkingStorageKey).HasMaxLength(512);
            entity.Property(x => x.WorkingSha256).HasMaxLength(64);
            entity.Property(x => x.DistributionRecipientName).HasMaxLength(200);
            entity.Property(x => x.DistributionRecipientEmail).HasMaxLength(256);
            entity.Ignore(x => x.HasWorkingDocument);

            entity.HasOne(x => x.Country)
                .WithMany(x => x.Submissions)
                .HasForeignKey(x => x.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CreatedBy)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.AssignedReviewer)
                .WithMany()
                .HasForeignKey(x => x.AssignedReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.Snapshots)
                .WithOne(x => x.Submission)
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.AuditEntries)
                .WithOne(x => x.Submission)
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentSnapshot>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => new { x.SubmissionId, x.Version }).IsUnique();
            entity.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.StorageKey).HasMaxLength(512).IsRequired();
            entity.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ReturnComment).HasMaxLength(2000);
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Details).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.Actor)
                .WithMany()
                .HasForeignKey(x => x.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
