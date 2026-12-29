namespace CourseRegistration.Core.Models;

public enum OperationStatus
{
    Enrolled,
    AddedToWaitlist,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    PrerequisiteNotMet,
    Dropped,
    LearnerNotEnrolled,
    EligibilityUpdated,
    LearnerNotWaitlisted,
    InvalidRequest
}

public sealed class OperationResult
{
    public OperationResult(OperationStatus status, string message, string? promotedLearnerId = null)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "Status must be a defined operation status.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (promotedLearnerId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(promotedLearnerId);
        }

        Status = status;
        Message = message;
        PromotedLearnerId = promotedLearnerId;
    }

    public OperationStatus Status { get; }

    public string Message { get; }

    public string? PromotedLearnerId { get; }
}