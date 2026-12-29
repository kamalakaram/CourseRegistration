using CourseRegistration.Core.Models;

namespace CourseRegistration.Core.Services;

public sealed class EnrollmentService
{
    private readonly CourseOffering _offering;

    public EnrollmentService(CourseOffering offering)
    {
        ArgumentNullException.ThrowIfNull(offering);

        _offering = offering;
    }

    public OperationResult Enroll(Learner learner)
    {
        lock (_offering.SynchronizationLock)
        {
            if (learner is null || string.IsNullOrWhiteSpace(learner.Id))
            {
                return new OperationResult(OperationStatus.InvalidRequest, "A learner with a valid ID is required.");
            }

            if (_offering.Enrolled.Any(enrolled => enrolled.Id == learner.Id))
            {
                return new OperationResult(OperationStatus.AlreadyEnrolled, "The learner is already enrolled.");
            }

            if (_offering.Waitlist.Any(entry => entry.Learner.Id == learner.Id))
            {
                return new OperationResult(OperationStatus.AlreadyWaitlisted, "The learner is already on the waitlist.");
            }

            if (!learner.MeetsPrerequisites)
            {
                return new OperationResult(OperationStatus.PrerequisiteNotMet, "The learner does not meet the prerequisites.");
            }

            if (_offering.Enrolled.Count < _offering.Capacity)
            {
                _offering.AddEnrolledLearner(learner);
                return new OperationResult(OperationStatus.Enrolled, "The learner was enrolled.");
            }

            _offering.AddWaitlistEntry(new WaitlistEntry(learner));
            return new OperationResult(OperationStatus.AddedToWaitlist, "The learner was added to the waitlist.");
        }
    }

    public OperationResult Drop(string learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new OperationResult(OperationStatus.InvalidRequest, "A valid learner ID is required.");
        }

        lock (_offering.SynchronizationLock)
        {
            if (!_offering.RemoveEnrolledLearner(learnerId))
            {
                return new OperationResult(OperationStatus.LearnerNotEnrolled, "The learner is not enrolled.");
            }

            var promotedLearnerId = PromoteWaitlist();
            var message = promotedLearnerId is null
                ? "The learner was dropped; no eligible waitlisted learner was available for promotion."
                : $"The learner was dropped and learner '{promotedLearnerId}' was promoted.";

            return new OperationResult(OperationStatus.Dropped, message, promotedLearnerId);
        }
    }

    public OperationResult UpdateWaitlistedLearnerEligibility(string learnerId, bool meetsPrerequisites)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return new OperationResult(OperationStatus.InvalidRequest, "A valid learner ID is required.");
        }

        lock (_offering.SynchronizationLock)
        {
            var waitlistedLearner = _offering.Waitlist
                .FirstOrDefault(entry => entry.Learner.Id == learnerId)
                ?.Learner;

            if (waitlistedLearner is null)
            {
                return new OperationResult(
                    OperationStatus.LearnerNotWaitlisted,
                    "The learner is not on the waitlist.");
            }

            waitlistedLearner.UpdatePrerequisiteEligibility(meetsPrerequisites);
            return new OperationResult(
                OperationStatus.EligibilityUpdated,
                "The learner's prerequisite eligibility was updated.");
        }
    }

    private string? PromoteWaitlist()
    {
        foreach (var entry in _offering.Waitlist)
        {
            if (!entry.Learner.MeetsPrerequisites)
            {
                continue;
            }

            if (_offering.TryPromoteWaitlistedLearner(entry.Learner.Id))
            {
                return entry.Learner.Id;
            }
        }

        return null;
    }
}