using CountryDocumentSubmission.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountryDocumentSubmission.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/current-user")]
public sealed class CurrentUserController : ControllerBase
{
    private readonly ISubmissionService _submissions;

    public CurrentUserController(ISubmissionService submissions)
    {
        _submissions = submissions;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        return Ok(await _submissions.GetCurrentUserAsync(cancellationToken));
    }
}
