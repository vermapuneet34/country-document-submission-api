using CountryDocumentSubmission.Application.Abstractions;
using CountryDocumentSubmission.Domain.Entities;
using CountryDocumentSubmission.Domain.Exceptions;

namespace CountryDocumentSubmission.Api.Auth;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.Items["CurrentAppUser"] is AppUser;

    public AppUser User =>
        _httpContextAccessor.HttpContext?.Items["CurrentAppUser"] as AppUser
        ?? throw new UnauthorizedException("Authentication is required.");
}
