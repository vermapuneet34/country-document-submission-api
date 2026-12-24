# Local testing

Start the API:

```powershell
dotnet run --project src/CountryDocumentSubmission.Api
```

Use Swagger at http://localhost:5088/swagger. For each protected call, click **Try it out**, enter `X-User-Id`, and click **Execute**. Confirm the current user with `GET /api/current-user`. You can also run the requests in `requests/local-scenarios.http`.

Sample files:

- `samples/alderwyn-decision-v1.pdf`
- `samples/alderwyn-decision-v2.pdf`

## Scenario 1 — Happy path

1. As `editor.alderwyn`, create a submission.
2. Upload `samples/alderwyn-decision-v1.pdf`.
3. List reviewers and assign Maya (`aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2`).
4. Submit the decision step. Confirm status `PendingReview` and snapshot version 1.
5. As `reviewer.alderwyn.maya`, approve.
6. Confirm status `Approved`, step `CountryDistribution`, and `approvedSnapshotId` set.
7. As `editor.alderwyn`, complete distribution with a recipient name.
8. Confirm status `Distributed`.
9. Get `/audit` and confirm the six actions from create through distribution.

## Scenario 2 — Return, revise, resubmit, preserve history

1. Create, upload v1, assign Maya, and submit.
2. As Maya, return with comment `Please add the annex.`
3. Confirm status `Returned`.
4. As the Editor, upload `samples/alderwyn-decision-v2.pdf`.
5. Resubmit. Confirm two snapshots.
6. Download snapshot 1 and confirm it is still the v1 file.
7. Approve. Confirm the approved snapshot is version 2.

## Scenario 3 — Authorization

| Action | User | Expected |
| --- | --- | --- |
| Any protected call with no header | anonymous | 401 |
| Create submission | `reviewer.alderwyn.maya` | 403 |
| Approve | `editor.alderwyn` | 403 |
| Approve a Maya assignment | `reviewer.alderwyn.jonas` | 403 |
| Read or approve an Alderwyn submission | `editor.brindara` or `reviewer.brindara.lena` | 403 |
| Assign Lena to an Alderwyn submission | `editor.alderwyn` | 403 |
| Complete distribution | assigned reviewer | 403 |

## Scenario 4 — Workflow guards

| Action | State | Expected |
| --- | --- | --- |
| Submit with no document | Draft | 409 |
| Submit with no reviewer | Draft | 409 |
| Upload a `.txt` file | Draft | 409 |
| Upload or change reviewer | PendingReview | 409 |
| Distribute | Draft or PendingReview | 409 |
| Return with a blank comment | PendingReview | 409 |
| Distribute twice | Distributed | 409 |

## Scenario 5 — Country isolation of lists

1. As `editor.alderwyn`, create a submission.
2. As `editor.brindara`, list submissions.
3. Confirm the Alderwyn submission is absent.

## Automated tests

```powershell
dotnet test
```

The test project covers the same scenarios through HTTP.

To replay the live API checks after the service is running:

```powershell
powershell -File scripts/verify-local.ps1
```
