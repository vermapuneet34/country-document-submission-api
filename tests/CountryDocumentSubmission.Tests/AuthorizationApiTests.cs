using System.Net;
using System.Net.Http.Json;
using CountryDocumentSubmission.Infrastructure.Seed;

namespace CountryDocumentSubmission.Tests;

public sealed class AuthorizationApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;

    public AuthorizationApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Missing_or_unknown_user_is_unauthorized()
    {
        var anonymous = _factory.CreateClient();
        var missing = await anonymous.GetAsync("/api/submissions");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        var unknown = _factory.CreateAuthenticatedClient("nobody.example");
        var unknownResponse = await unknown.GetAsync("/api/current-user");
        Assert.Equal(HttpStatusCode.Unauthorized, unknownResponse.StatusCode);
    }

    [Fact]
    public async Task Reviewer_cannot_create_or_submit()
    {
        var reviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerMaya);
        var create = await reviewer.PostAsJsonAsync("/api/submissions", new { title = "Reviewer draft" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Editor_cannot_approve_or_return()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var created = await PreparePendingAsync(editor);

        var approve = await editor.PostAsync($"/api/submissions/{created.Id}/decision/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);

        var returned = await editor.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/decision/return",
            new { comment = "Editor cannot return" });
        Assert.Equal(HttpStatusCode.Forbidden, returned.StatusCode);
    }

    [Fact]
    public async Task Unassigned_same_country_reviewer_cannot_approve()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var otherReviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerJonas);
        var created = await PreparePendingAsync(editor);

        var approve = await otherReviewer.PostAsync($"/api/submissions/{created.Id}/decision/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);
    }

    [Fact]
    public async Task Cross_country_users_cannot_read_or_act()
    {
        var alderwynEditor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var brindaraEditor = _factory.CreateAuthenticatedClient(TestUsers.BrindaraEditor);
        var brindaraReviewer = _factory.CreateAuthenticatedClient(TestUsers.BrindaraReviewerLena);
        var created = await PreparePendingAsync(alderwynEditor);

        var read = await brindaraEditor.GetAsync($"/api/submissions/{created.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);

        var approve = await brindaraReviewer.PostAsync($"/api/submissions/{created.Id}/decision/approve", null);
        Assert.Equal(HttpStatusCode.Forbidden, approve.StatusCode);

        var audit = await brindaraEditor.GetAsync($"/api/submissions/{created.Id}/audit");
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
    }

    [Fact]
    public async Task Editor_cannot_assign_reviewer_from_another_country_or_an_editor()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var createdResponse = await editor.PostAsJsonAsync("/api/submissions", new { title = "Assignment rules" });
        var created = await createdResponse.ReadAsAsync<SubmissionDto>();

        var otherCountry = await editor.PutAsJsonAsync(
            $"/api/submissions/{created.Id}/reviewer",
            new { reviewerId = SeedIds.BrindaraReviewerLenaId });
        Assert.Equal(HttpStatusCode.Forbidden, otherCountry.StatusCode);

        var editorAsReviewer = await editor.PutAsJsonAsync(
            $"/api/submissions/{created.Id}/reviewer",
            new { reviewerId = SeedIds.AlderwynEditorId });
        Assert.Equal(HttpStatusCode.Forbidden, editorAsReviewer.StatusCode);
    }

    [Fact]
    public async Task Eligible_reviewers_are_limited_to_the_editors_country()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var response = await editor.GetAsync("/api/reviewers");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reviewers = await response.ReadAsAsync<List<UserDto>>();

        Assert.Equal(2, reviewers.Count);
        Assert.All(reviewers, r => Assert.Equal(SeedIds.AlderwynCountryId, r.CountryId));
        Assert.DoesNotContain(reviewers, r => r.UserName == TestUsers.BrindaraReviewerLena);
    }

    [Fact]
    public async Task Reviewer_cannot_complete_distribution()
    {
        var editor = _factory.CreateAuthenticatedClient(TestUsers.AlderwynEditor);
        var reviewer = _factory.CreateAuthenticatedClient(TestUsers.AlderwynReviewerMaya);
        var created = await PreparePendingAsync(editor);
        var approve = await reviewer.PostAsync($"/api/submissions/{created.Id}/decision/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        var distribute = await reviewer.PostAsJsonAsync(
            $"/api/submissions/{created.Id}/distribution",
            new { recipientName = "Should fail" });
        Assert.Equal(HttpStatusCode.Forbidden, distribute.StatusCode);
    }

    private static async Task<SubmissionDto> PreparePendingAsync(HttpClient editor)
    {
        var createdResponse = await editor.PostAsJsonAsync("/api/submissions", new { title = "Authz case" });
        var created = await createdResponse.ReadAsAsync<SubmissionDto>();
        var upload = await editor.PostAsync($"/api/submissions/{created.Id}/document", TestDocuments.PdfUpload("decision.pdf", "authz"));
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var assign = await editor.PutAsJsonAsync(
            $"/api/submissions/{created.Id}/reviewer",
            new { reviewerId = SeedIds.AlderwynReviewerMayaId });
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        var submit = await editor.PostAsync($"/api/submissions/{created.Id}/decision/submit", null);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        return await submit.ReadAsAsync<SubmissionDto>();
    }
}
