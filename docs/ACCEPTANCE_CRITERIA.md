# Acceptance criteria

These criteria describe the expected behavior of the Country Document Submission API.

## AC-01 Create a submission

**Given** a Country Editor  
**When** the Editor creates a submission with a title  
**Then** the submission is stored for the Editor's country  
**And** the status is `Draft`  
**And** the current step is `CountryDecision`  
**And** an audit entry `SubmissionCreated` is recorded

## AC-02 Upload a decision document

**Given** a draft or returned submission in the Editor's country  
**When** the Editor uploads a PDF or DOCX  
**Then** the working document is stored  
**And** the audit trail records `DocumentUploaded` or `DocumentRevised`

## AC-03 Reject unsupported documents

**Given** a draft submission  
**When** the Editor uploads a file that is not PDF or DOCX  
**Then** the API rejects the upload  
**And** the working document is unchanged

## AC-04 Assign an eligible reviewer

**Given** a draft or returned submission  
**When** the Editor assigns a Country Reviewer from the same country  
**Then** that reviewer becomes the assigned reviewer  
**And** the audit trail records `ReviewerAssigned`

## AC-05 Reject ineligible reviewers

**Given** a draft submission  
**When** the Editor assigns a user who is not a Country Reviewer for that country  
**Then** the API returns forbidden  
**And** the assignment is unchanged

## AC-06 Submit the country decision step

**Given** a draft or returned submission with a working document and an assigned reviewer  
**When** the Editor submits the decision step  
**Then** an immutable snapshot of the current document is created  
**And** the status becomes `PendingReview`  
**And** the audit trail records `DecisionStepSubmitted`

## AC-07 Submit guards

**Given** a draft submission  
**When** the Editor submits without a document or without a reviewer  
**Then** the API rejects the submit  
**And** no snapshot is created

## AC-08 Approve the decision step

**Given** a submission in `PendingReview`  
**When** the assigned Country Reviewer for that country approves it  
**Then** the status becomes `Approved`  
**And** the current step becomes `CountryDistribution`  
**And** the approved snapshot is marked and retained  
**And** the audit trail records `DecisionApproved`

## AC-09 Return the decision step

**Given** a submission in `PendingReview`  
**When** the assigned reviewer returns it with a comment  
**Then** the status becomes `Returned`  
**And** the current step remains `CountryDecision`  
**And** the snapshot stores the return comment  
**And** the audit trail records `DecisionReturned`

## AC-10 Return requires a comment

**Given** a submission in `PendingReview`  
**When** the assigned reviewer returns it with an empty comment  
**Then** the API rejects the return

## AC-11 Revise and resubmit after return

**Given** a returned submission  
**When** the Editor uploads a revised document and resubmits  
**Then** a new snapshot version is created  
**And** earlier snapshots remain available with their original bytes  
**And** the status becomes `PendingReview`

## AC-12 Approved snapshot is preserved

**Given** a submission that was returned once and later approved  
**When** approval succeeds  
**Then** `ApprovedSnapshotId` points at the snapshot that was approved  
**And** earlier snapshots stay in history and are not marked approved

## AC-13 Complete country distribution

**Given** an approved submission  
**When** the Editor records a recipient  
**Then** the status becomes `Distributed`  
**And** the recipient is stored  
**And** the audit trail records `DistributionCompleted`

## AC-14 Distribution order is fixed

**Given** a submission that is not approved  
**When** the Editor tries to complete distribution  
**Then** the API rejects the action

## AC-15 Decision step cannot change while pending or after approval

**Given** a submission in `PendingReview`, `Approved`, or `Distributed`  
**When** the Editor tries to upload a document or change the reviewer  
**Then** the API rejects the action

## AC-16 Only Editors submit

**Given** a Country Reviewer  
**When** the reviewer tries to create, upload, assign, submit, or distribute  
**Then** the API returns forbidden

## AC-17 Only the assigned reviewer decides

**Given** a pending submission  
**When** an unassigned reviewer from the same country tries to approve or return  
**Then** the API returns forbidden

## AC-18 Country scope

**Given** a user from another country  
**When** that user reads the submission, snapshots, document, or audit trail, or tries to act on it  
**Then** the API returns forbidden

## AC-19 Audit trail retrieval

**Given** a submission with workflow actions  
**When** a user from the same country requests the audit trail  
**Then** the API returns the actions in chronological order, including actor and details

## AC-20 Authentication for local use

**Given** a request with no `X-User-Id` header, or with an unknown user  
**When** a protected endpoint is called  
**Then** the API returns unauthorized

## AC-21 Automated tests

**Given** the repository  
**When** `dotnet test` is run  
**Then** the important workflow, history, and authorization behaviors are covered by automated tests
