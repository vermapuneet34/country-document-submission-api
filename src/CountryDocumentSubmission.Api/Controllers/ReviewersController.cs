using CountryDocumentSubmission.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountryDocumentSubmission.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reviewers")]
public sealed class ReviewersController : ControllerBase
{
    private readonly ISubmissionService _submissions;

    public ReviewersController(ISubmissionService submissions)
    {
        _submissions = submissions;
    }

    [HttpGet]
    public async Task<IActionResult> GetEligible(CancellationToken cancellationToken)
    {
        return Ok(await _submissions.GetEligibleReviewersAsync(cancellationToken));
    }
}
