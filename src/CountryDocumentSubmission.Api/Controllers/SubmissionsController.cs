using CountryDocumentSubmission.Application.Contracts;
using CountryDocumentSubmission.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CountryDocumentSubmission.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/submissions")]
public sealed class SubmissionsController : ControllerBase
{
    private readonly ISubmissionService _submissions;

    public SubmissionsController(ISubmissionService submissions)
    {
        _submissions = submissions;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        return Ok(await _submissions.ListSubmissionsAsync(cancellationToken));
    }

    [HttpGet("{submissionId:guid}")]
    public async Task<IActionResult> Get(Guid submissionId, CancellationToken cancellationToken)
    {
        return Ok(await _submissions.GetSubmissionAsync(submissionId, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubmissionRequest request, CancellationToken cancellationToken)
    {
        var created = await _submissions.CreateSubmissionAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { submissionId = created.Id }, created);
    }

    [HttpPost("{submissionId:guid}/document")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadDocument(Guid submissionId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest(new { detail = "A document file is required." });
        }

        await using var stream = file.OpenReadStream();
        var updated = await _submissions.UploadDocumentAsync(
            submissionId,
            file.FileName,
            file.ContentType,
            stream,
            file.Length,
            cancellationToken);

        return Ok(updated);
    }

    [HttpGet("{submissionId:guid}/document")]
    public async Task<IActionResult> DownloadDocument(Guid submissionId, CancellationToken cancellationToken)
    {
        var file = await _submissions.DownloadWorkingDocumentAsync(submissionId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPut("{submissionId:guid}/reviewer")]
    public async Task<IActionResult> AssignReviewer(
        Guid submissionId,
        [FromBody] AssignReviewerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _submissions.AssignReviewerAsync(submissionId, request, cancellationToken));
    }

    [HttpPost("{submissionId:guid}/decision/submit")]
    public async Task<IActionResult> SubmitDecision(Guid submissionId, CancellationToken cancellationToken)
    {
        return Ok(await _submissions.SubmitDecisionAsync(submissionId, cancellationToken));
    }

    [HttpPost("{submissionId:guid}/decision/approve")]
    public async Task<IActionResult> Approve(Guid submissionId, CancellationToken cancellationToken)
    {
        return Ok(await _submissions.ApproveAsync(submissionId, cancellationToken));
    }

    [HttpPost("{submissionId:guid}/decision/return")]
    public async Task<IActionResult> Return(
        Guid submissionId,
        [FromBody] ReturnSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _submissions.ReturnAsync(submissionId, request, cancellationToken));
    }

    [HttpPost("{submissionId:guid}/distribution")]
    public async Task<IActionResult> CompleteDistribution(
        Guid submissionId,
        [FromBody] CompleteDistributionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _submissions.CompleteDistributionAsync(submissionId, request, cancellationToken));
    }

    [HttpGet("{submissionId:guid}/snapshots")]
    public async Task<IActionResult> ListSnapshots(Guid submissionId, CancellationToken cancellationToken)
    {
        return Ok(await _submissions.ListSnapshotsAsync(submissionId, cancellationToken));
    }

    [HttpGet("{submissionId:guid}/snapshots/{snapshotId:guid}/content")]
    public async Task<IActionResult> DownloadSnapshot(Guid submissionId, Guid snapshotId, CancellationToken cancellationToken)
    {
        var file = await _submissions.DownloadSnapshotAsync(submissionId, snapshotId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("{submissionId:guid}/audit")]
    public async Task<IActionResult> GetAudit(Guid submissionId, CancellationToken cancellationToken)
    {
        return Ok(await _submissions.GetAuditTrailAsync(submissionId, cancellationToken));
    }
}
