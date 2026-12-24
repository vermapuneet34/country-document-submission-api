# Architecture

## Purpose

The service manages a fixed two-step country submission workflow:

1. Country decision
2. Country distribution

The steps and their order cannot be changed by API clients.

## Solution layout

```
src/
  CountryDocumentSubmission.Api             HTTP, auth header, Swagger, error mapping
  CountryDocumentSubmission.Application     Use cases, authorization, DTO mapping
  CountryDocumentSubmission.Domain          Entities, workflow rules, domain errors
  CountryDocumentSubmission.Infrastructure  EF Core SQLite, file storage, seed data
tests/
  CountryDocumentSubmission.Tests           Domain and HTTP integration tests
```

Dependencies point inward:

`Api -> Application -> Domain`  
`Api -> Infrastructure -> Application + Domain`

## Workflow state machine

```
Draft
  | upload document, assign reviewer
  v
PendingReview  --return-->  Returned
  | approve                    | revise document, resubmit
  v                            v
Approved                   PendingReview
  | record recipient
  v
Distributed
```

Allowed Editor edits on the decision step: `Draft` and `Returned` only.

## Data model

- `Country` — fictional country
- `AppUser` — editor or reviewer, scoped to one country
- `Submission` — workflow record, working document metadata, assignment, distribution
- `DocumentSnapshot` — immutable copy created at each decision submit
- `AuditEntry` — append-only action history

Working document bytes and snapshot bytes are stored on disk. The database stores metadata, hashes, and storage keys.

## Snapshot rule

On each decision submit, the service copies the current working file to a new snapshot path. Later working-document uploads write a new working file. They do not overwrite snapshot files. Approval marks the latest snapshot and stores `ApprovedSnapshotId`.

## Authorization design

Authentication is a development header. After the user is resolved, every use case checks:

1. The caller is authenticated
2. The caller's country matches the submission country
3. The caller's role is allowed for the action
4. For approve/return, the caller is the assigned reviewer

These checks live in `SubmissionService`, so they apply even if a controller is added later.

## Error mapping

| Domain error | HTTP |
| --- | --- |
| Missing or unknown user | 401 |
| Role, assignment, or country violation | 403 |
| Missing submission or file | 404 |
| Illegal workflow transition or invalid upload | 409 |

## Local runtime

- Database: `src/CountryDocumentSubmission.Api/country-document-submission.db`
- Files: `src/CountryDocumentSubmission.Api/storage/working` and `src/CountryDocumentSubmission.Api/storage/snapshots`
- Current user: `GET /api/current-user`
- Seed: two fictional countries and five users
- Docs: Swagger UI in Development
