# Country Document Submission API

Backend take-home for a simplified country document workflow. Country Editors prepare a submission, an assigned Country Reviewer approves or returns it, and the Editor then records country distribution.

This repository is source only. It is not initialized as a git repository.

## What this service does

A submission is the workflow record. It holds the working document, immutable decision snapshots, the assigned reviewer, distribution details, and an audit trail.

The workflow has two fixed steps, in this order:

1. **Country decision** — the Editor uploads a PDF or DOCX, selects an eligible Country Reviewer for the same country, and submits. The Reviewer approves or returns the step.
2. **Country distribution** — after approval, the Editor records a recipient. The step is then complete. No email or external delivery is sent.

Each decision-step submission copies the current document into an immutable snapshot. If the Reviewer returns the submission, the Editor may revise the working document and resubmit. Earlier snapshots stay in history. Approval keeps the snapshot that was approved.

## Technology choices

- .NET 10 LTS, ASP.NET Core, C#
- SQLite through Entity Framework Core
- Local disk storage for working documents and snapshots
- Header-based authentication for local development (`X-User-Id`)
- xUnit integration tests with `WebApplicationFactory`

SQLite is a relational database that runs with no extra server. Authentication is simplified, and authorization is enforced in the service layer.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Run the API

From the repository root:

```powershell
dotnet restore
dotnet run --project src/CountryDocumentSubmission.Api
```

Then open:

- Swagger UI: http://localhost:5088/swagger
- Health: http://localhost:5088/health

No SQL Server or other database install is required. On first start the API creates:

- `src/CountryDocumentSubmission.Api/country-document-submission.db`
- `src/CountryDocumentSubmission.Api/storage/working`
- `src/CountryDocumentSubmission.Api/storage/snapshots`

and seeds fictional countries and users.

In Swagger, open an endpoint, click **Try it out**, enter `X-User-Id`, then click **Execute**. Fill `X-User-Id` on every protected call. The Authorize button does not send this header.

## Run the tests

```powershell
dotnet test
```

The tests start the API in-process, use a temporary SQLite database, and cover the happy path, return/resubmit history, authorization, and workflow guards.

## Seeded fictional users

Send the username or GUID in the `X-User-Id` header.

| Username | Role | Country |
| --- | --- | --- |
| `editor.alderwyn` | Country Editor | Republic of Alderwyn (`ALD`) |
| `reviewer.alderwyn.maya` | Country Reviewer | Republic of Alderwyn (`ALD`) |
| `reviewer.alderwyn.jonas` | Country Reviewer | Republic of Alderwyn (`ALD`) |
| `editor.brindara` | Country Editor | Kingdom of Brindara (`BRI`) |
| `reviewer.brindara.lena` | Country Reviewer | Kingdom of Brindara (`BRI`) |

Example:

```http
GET /api/current-user
X-User-Id: editor.alderwyn
```

## Sample request bodies

Create a submission:

```json
{ "title": "Alderwyn fictional water safety brief" }
```

Assign a reviewer:

```json
{ "reviewerId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2" }
```

Return for revision:

```json
{ "comment": "Please add the annex." }
```

Complete distribution:

```json
{
  "recipientName": "Alderwyn Ministry Desk",
  "recipientEmail": "desk@alderwyn.example"
}
```

Upload a document as multipart form field `file`. Sample files are in `samples/`.

## Main API endpoints

| Method | Path | Who | Purpose |
| --- | --- | --- | --- |
| GET | `/api/current-user` | Any seeded user | Current user and country |
| GET | `/api/reviewers` | Editor | Eligible reviewers in the Editor's country |
| POST | `/api/submissions` | Editor | Create a draft submission |
| GET | `/api/submissions` | Same country | List country-scoped submissions |
| GET | `/api/submissions/{id}` | Same country | Get one submission |
| POST | `/api/submissions/{id}/document` | Editor | Upload or revise the working document |
| GET | `/api/submissions/{id}/document` | Same country | Download the working document |
| PUT | `/api/submissions/{id}/reviewer` | Editor | Assign an eligible reviewer |
| POST | `/api/submissions/{id}/decision/submit` | Editor | Submit the decision step and create a snapshot |
| POST | `/api/submissions/{id}/decision/approve` | Assigned reviewer | Approve the current snapshot |
| POST | `/api/submissions/{id}/decision/return` | Assigned reviewer | Return for revision |
| POST | `/api/submissions/{id}/distribution` | Editor | Record the recipient and complete distribution |
| GET | `/api/submissions/{id}/snapshots` | Same country | List immutable snapshots |
| GET | `/api/submissions/{id}/snapshots/{snapshotId}/content` | Same country | Download a snapshot |
| GET | `/api/submissions/{id}/audit` | Same country | Retrieve the audit trail |

## Authorization rules

- Access is scoped by country. A user cannot read or act on another country's submission.
- Only Country Editors may create submissions, upload documents, assign reviewers, submit the decision step, and complete distribution.
- Only Country Reviewers may approve or return.
- Only the assigned reviewer for that submission may approve or return it.
- A reviewer from the same country who was not assigned is rejected.
- A reviewer or editor from another country is rejected.

## Important assumptions

- One Editor role and one Reviewer role per user is enough for this exercise. A user belongs to exactly one country.
- Reviewers can see all submissions in their country, but they can approve or return only submissions assigned to them.
- Recipients are recorded as a name and optional email. Distribution does not send a notification.
- Working documents may be replaced only in `Draft` or `Returned`. Snapshots are never overwritten.
- PDF and DOCX are the accepted upload types. Maximum size is 10 MB.
- Schema creation uses `EnsureCreated` plus seed data. That is enough for a local exercise; a production service would use migrations.
- Authentication is a development header, not a production identity provider. The workflow rules still run on every request.
- `GET /api/current-user` returns the caller resolved from `X-User-Id`.

## Trade-offs

- SQLite keeps local setup small. The data model is relational and can move to SQL Server or PostgreSQL with a provider change.
- Files live on disk so snapshot bytes stay independent of the database. A production service would use object storage.
- The API is resource-oriented around submissions and explicit workflow actions. That makes the two-step process visible in the route list.
- Integration tests exercise HTTP, persistence, file storage, and authorization together, which matches the assignment's focus on workflow behavior.

## Further reading

- [Acceptance criteria](docs/ACCEPTANCE_CRITERIA.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Local testing scenarios](docs/LOCAL_TESTING.md)
- [AI-assisted drafting sketch](docs/AI_BONUS.md)
