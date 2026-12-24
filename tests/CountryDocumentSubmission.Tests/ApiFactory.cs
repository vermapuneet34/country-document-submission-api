using CountryDocumentSubmission.Infrastructure.Persistence;
using CountryDocumentSubmission.Infrastructure.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CountryDocumentSubmission.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cds-tests", Guid.NewGuid().ToString("N"));

    public string DatabasePath => Path.Combine(_root, "test.db");
    public string StoragePath => Path.Combine(_root, "storage");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(StoragePath);

        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={DatabasePath}");
        builder.UseSetting("FileStorage:RootPath", StoragePath);
    }

    public HttpClient CreateAuthenticatedClient(string userName)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", userName);
        return client;
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await SeedData.EnsureSeededAsync(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_root))
        {
            try
            {
                Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
