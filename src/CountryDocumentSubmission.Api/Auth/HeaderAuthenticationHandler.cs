using System.Security.Claims;
using System.Text.Encodings.Web;
using CountryDocumentSubmission.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CountryDocumentSubmission.Api.Auth;

public sealed class HeaderAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly AppDbContext _db;

    public HeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppDbContext db)
        : base(options, logger, encoder)
    {
        _db = db;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderAuthenticationDefaults.HeaderName, out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var raw = headerValues.ToString().Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            return AuthenticateResult.Fail("X-User-Id header is empty.");
        }

        var user = Guid.TryParse(raw, out var userId)
            ? await _db.UserSet.Include(u => u.Country).FirstOrDefaultAsync(u => u.Id == userId)
            : await _db.UserSet.Include(u => u.Country).FirstOrDefaultAsync(u => u.UserName == raw);

        if (user is null)
        {
            return AuthenticateResult.Fail("Unknown user.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("country_id", user.CountryId.ToString())
        };

        var identity = new ClaimsIdentity(claims, HeaderAuthenticationDefaults.Scheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, HeaderAuthenticationDefaults.Scheme);
        Context.Items["CurrentAppUser"] = user;
        return AuthenticateResult.Success(ticket);
    }
}
