namespace CountryDocumentSubmission.Domain.Enums;

public enum AuditAction
{
    SubmissionCreated = 1,
    DocumentUploaded = 2,
    DocumentRevised = 3,
    ReviewerAssigned = 4,
    DecisionStepSubmitted = 5,
    DecisionApproved = 6,
    DecisionReturned = 7,
    DistributionCompleted = 8
}
