namespace CountryDocumentSubmission.Domain.Exceptions;

public class WorkflowException : DomainException
{
    public WorkflowException(string message) : base(message)
    {
    }
}
