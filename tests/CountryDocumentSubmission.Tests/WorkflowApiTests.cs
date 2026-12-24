using System.Net;
using System.Net.Http.Json;
using CountryDocumentSubmission.Domain.Enums;
using CountryDocumentSubmission.Infrastructure.Seed;

namespace CountryDocumentSubmission.Tests;

public sealed class WorkflowApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;

    public WorkflowApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Happy_path_completes_decision_and_distribution()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var reviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerMaya);

        var created = await CreateSubmissionAsync(editor, "Alderwyn water safety brief");
        Assert.Equal(SubmissionStatus.Draft, created.Status);
        Assert.Equal(WorkflowStep.CountryDecision, created.CurrentStep);

        var uploaded = await UploadAsync(editor, created.Id, "decision-v1.pdf", "v1");
        Assert.Equal("decision-v1.pdf", uploaded.WorkingDocument?.FileName);

        var assigned = await AssignAsync(editor, created.Id, SeedIds.AlderwynReviewerMayaId);
        Assert.Equal(SeedIds.AlderwynReviewerMayaId, assigned.AssignedReviewerId);

        var submitted = await PostAsync(editor, $"/api/submissions/{created.Id}/decision/submit");
        Assert.Equal(SubmissionStatus.PendingReview, submitted.Status);
        Assert.Single(submitted.Snapshots);
        Assert.Equal(1, submitted.Snapshots[0].Version);

        var approved = await PostAsync(reviewer, $"/api/submissions/{created.Id}/decision/approve");
        Assert.Equal(SubmissionStatus.Approved, approved.Status);
        Assert.Equal(WorkflowStep.CountryDistribution, approved.CurrentStep);
        Assert.Equal(approved.Snapshots[0].Id, approved.ApprovedSnapshotId);
        Assert.True(approved.Snapshots[0].IsApprovedSnapshot);

        var distributedResponse = await editor.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/distribution",
            new { recipientName = "Alderwyn Ministry Desk", recipientEmail = "desk@alderwyn.example" });
        Assert.Equal(HttpStatusCode.OK, distributedResponse.StatusCode);
        var distributed = await distributedResponse.ReadAsAsync<SubmissionDto>();
        Assert.Equal(SubmissionStatus.Distributed, distributed.Status);
        Assert.Equal("Alderwyn Ministry Desk", distributed.DistributionRecipientName);

        var audit = await editor.GetAsync($"/api/submissions/{created.Id}/audit");
        var entries = await audit.ReadAsAsync<List<AuditDto>>();
        Assert.Equal(
            [
                AuditAction.SubmissionCreated,
                AuditAction.DocumentUploaded,
                AuditAction.ReviewerAssigned,
                AuditAction.DecisionStepSubmitted,
                AuditAction.DecisionApproved,
                AuditAction.DistributionCompleted
            ],
            entries.Select(e => e.Action).ToArray());
    }

    [Fact]
    public async Task Returned_submission_can_be_revised_and_resubmitted_without_losing_history()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var reviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerMaya);

        var created = await CreateSubmissionAsync(editor, "Alderwyn curriculum note");
        await UploadAsync(editor, created.Id, "decision-v1.pdf", "original-bytes");
        await AssignAsync(editor, created.Id, SeedIds.AlderwynReviewerMayaId);
        var submitted = await PostAsync(editor, $"/api/submissions/{created.Id}/decision/submit");
        var firstSnapshot = submitted.Snapshots.Single();

        var returnedResponse = await reviewer.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/decision/return",
            new { comment = "Please add the annex." });
        Assert.Equal(HttpStatusCode.OK, returnedResponse.StatusCode);
        var returned = await returnedResponse.ReadAsAsync<SubmissionDto>();
        Assert.Equal(SubmissionStatus.Returned, returned.Status);
        Assert.Equal("Please add the annex.", returned.Snapshots[0].ReturnComment);

        var revised = await UploadAsync(editor, created.Id, "decision-v2.pdf", "revised-bytes");
        Assert.Equal("decision-v2.pdf", revised.WorkingDocument?.FileName);

        var resubmitted = await PostAsync(editor, $"/api/submissions/{created.Id}/decision/submit");
        Assert.Equal(SubmissionStatus.PendingReview, resubmitted.Status);
        Assert.Equal(2, resubmitted.Snapshots.Count);
        Assert.Equal(firstSnapshot.Sha256, resubmitted.Snapshots[0].Sha256);
        Assert.NotEqual(resubmitted.Snapshots[0].Sha256, resubmitted.Snapshots[1].Sha256);

        var originalContent = await editor.GetByteArrayAsync($"/api/submissions/{created.Id}/snapshots/{firstSnapshot.Id}/content");
        Assert.Equal(TestDocuments.Pdf("original-bytes"), originalContent);

        var approved = await PostAsync(reviewer, $"/api/submissions/{created.Id}/decision/approve");
        Assert.Equal(approved.Snapshots[1].Id, approved.ApprovedSnapshotId);
        Assert.False(approved.Snapshots[0].IsApprovedSnapshot);
        Assert.True(approved.Snapshots[1].IsApprovedSnapshot);
    }

    [Fact]
    public async Task Submit_requires_document_and_assigned_reviewer()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var created = await CreateSubmissionAsync(editor, "Incomplete draft");

        var missingDocument = await editor.PostAsync($"/api/submissions/{created.Id}/decision/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, missingDocument.StatusCode);

        await UploadAsync(editor, created.Id, "decision.pdf", "ready");
        var missingReviewer = await editor.PostAsync($"/api/submissions/{created.Id}/decision/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, missingReviewer.StatusCode);
    }

    [Fact]
    public async Task Distribution_cannot_run_before_approval_and_decision_cannot_be_edited_while_pending()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var created = await CreateReadyForReviewAsync(editor);

        var earlyDistribution = await editor.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/distribution",
            new { recipientName = "Too Early" });
        Assert.Equal(HttpStatusCode.Conflict, earlyDistribution.StatusCode);

        var uploadWhilePending = await editor.PostAsync(
            $"/api/submissions/{created.Id}/document",
            TestDocuments.PdfUpload("late.pdf", "late"));
        Assert.Equal(HttpStatusCode.Conflict, uploadWhilePending.StatusCode);
    }

    [Fact]
    public async Task Return_requires_a_comment()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var reviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerMaya);
        var created = await CreateReadyForReviewAsync(editor);

        var response = await reviewer.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/decision/return",
            new { comment = "  " });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Invalid_file_types_are_rejected()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var created = await CreateSubmissionAsync(editor, "Wrong file");

        var response = await editor.PostAsync($"/api/submissions/{created.Id}/document", TestDocuments.TextUpload());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task<SubmissionDto> CreateReadyForReviewAsync(HttpClient editor)
    {
        var created = await CreateSubmissionAsync(editor, "Ready for review");
        await UploadAsync(editor, created.Id, "decision.pdf", "ready");
        await AssignAsync(editor, created.Id, SeedIds.AlderwynReviewerMayaId);
        return await PostAsync(editor, $"/api/submissions/{created.Id}/decision/submit");
    }

    private static async Task<SubmissionDto> CreateSubmissionAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/submissions", new { title });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsAsync<SubmissionDto>();
    }

    private static async Task<SubmissionDto> UploadAsync(HttpClient client, Guid id, string fileName, string marker)
    {
        var response = await client.PostAsync($"/api/submissions/{id}/document", TestDocuments.PdfUpload(fileName, marker));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsAsync<SubmissionDto>();
    }

    private static async Task<SubmissionDto> AssignAsync(HttpClient client, Guid id, Guid reviewerId)
    {
        var response = await client.PutAsJsonAsync($"/api/submissions/{id}/reviewer", new { reviewerId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsAsync<SubmissionDto>();
    }

    private static async Task<SubmissionDto> PostAsync(HttpClient client, string url)
    {
        var response = await client.PostAsync(url, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadAsAsync<SubmissionDto>();
    }
}
