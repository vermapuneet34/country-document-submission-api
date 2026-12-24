using CountryDocumentSubmission.Api.Auth;
using CountryDocumentSubmission.Api.Middleware;
using CountryDocumentSubmission.Application;
using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Application.Options;
using CountryDocumentSubmission.Infrastructure;
using CountryDocumentSubmission.Infrastructure.Persistence;
using CountryDocumentSubmission.Infrastructure.Seed;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.Configure<DocumentUploadOptions>(builder.Configuration.GetSection(DocumentUploadOptions.SectionName));
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DocumentUploadOptions>>().Value);

builder.Services
    .AddAuthentication(HeaderAuthenticationDefaults.Scheme)
    .AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(HeaderAuthenticationDefaults.Scheme, _ => { });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Country Document Submission API",
        Version = "v1",
        Description = "Two-step country decision and distribution workflow. Authenticate with the X-User-Id header using a seeded username or GUID."
    });

    options.AddSecurityDefinition("UserId", new OpenApiSecurityScheme
    {
        Name = HeaderAuthenticationDefaults.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Seeded username, for example editor.alderwyn"
    });
    options.OperationFilter<UserIdHeaderOperationFilter>();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.EnsureSeededAsync(db);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

public partial class Program;
