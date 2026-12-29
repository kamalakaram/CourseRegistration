using CourseRegistration.Core.Models;
using CourseRegistration.Core.Services;

namespace CourseRegistration.Tests;

public class WaitlistPromotionTests
{
    [Fact]
    public void Drop_PromotesEarliestEligibleLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("first", true));
        service.Enroll(new Learner("second", true));

        var result = service.Drop("enrolled");

        Assert.Equal("first", result.PromotedLearnerId);
        Assert.Equal("first", Assert.Single(offering.Enrolled).Id);
        Assert.Equal("second", Assert.Single(offering.Waitlist).Learner.Id);
    }

    [Fact]
    public void Drop_PreservesFifoOrderAmongEligibleWaitlistedLearners()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("first", true));
        service.Enroll(new Learner("second", true));
        service.Enroll(new Learner("third", true));

        service.Drop("enrolled");

        Assert.Equal("first", Assert.Single(offering.Enrolled).Id);
        Assert.Equal(new[] { "second", "third" }, offering.Waitlist.Select(entry => entry.Learner.Id));
    }

    [Fact]
    public void Drop_SkipsButRetainsIneligibleLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("ineligible", true));
        service.Enroll(new Learner("eligible", true));
        var updateResult = service.UpdateWaitlistedLearnerEligibility("ineligible", false);

        var result = service.Drop("enrolled");

        Assert.Equal(OperationStatus.EligibilityUpdated, updateResult.Status);
        Assert.Equal("eligible", result.PromotedLearnerId);
        Assert.Equal("eligible", Assert.Single(offering.Enrolled).Id);
        Assert.Equal("ineligible", Assert.Single(offering.Waitlist).Learner.Id);
    }

    [Fact]
    public void Drop_SkipsMultipleIneligibleLearnersBeforePromotingEligibleLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("ineligible-1", true));
        service.Enroll(new Learner("ineligible-2", true));
        service.Enroll(new Learner("eligible", true));
        var firstUpdate = service.UpdateWaitlistedLearnerEligibility("ineligible-1", false);
        var secondUpdate = service.UpdateWaitlistedLearnerEligibility("ineligible-2", false);

        var result = service.Drop("enrolled");

        Assert.Equal(OperationStatus.EligibilityUpdated, firstUpdate.Status);
        Assert.Equal(OperationStatus.EligibilityUpdated, secondUpdate.Status);
        Assert.Equal("eligible", result.PromotedLearnerId);
        Assert.Equal(new[] { "eligible" }, offering.Enrolled.Select(learner => learner.Id));
        Assert.Equal(
            new[] { "ineligible-1", "ineligible-2" },
            offering.Waitlist.Select(entry => entry.Learner.Id));
    }

    [Fact]
    public void Drop_PreservesRelativeOrderOfRemainingWaitlistedLearners()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("ineligible-before", true));
        service.Enroll(new Learner("promoted", true));
        service.Enroll(new Learner("ineligible-after", true));
        service.Enroll(new Learner("eligible-after", true));
        service.UpdateWaitlistedLearnerEligibility("ineligible-before", false);
        service.UpdateWaitlistedLearnerEligibility("ineligible-after", false);

        service.Drop("enrolled");

        Assert.Equal("promoted", Assert.Single(offering.Enrolled).Id);
        Assert.Equal(
            new[] { "ineligible-before", "ineligible-after", "eligible-after" },
            offering.Waitlist.Select(entry => entry.Learner.Id));
    }

    [Fact]
    public void Drop_LeavesSeatAvailableWhenNoWaitlistedLearnerIsEligible()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("ineligible-1", true));
        service.Enroll(new Learner("ineligible-2", true));
        service.UpdateWaitlistedLearnerEligibility("ineligible-1", false);
        service.UpdateWaitlistedLearnerEligibility("ineligible-2", false);

        var result = service.Drop("enrolled");
        var nextEnrollment = service.Enroll(new Learner("new-eligible", true));

        Assert.Null(result.PromotedLearnerId);
        Assert.Equal(OperationStatus.Enrolled, nextEnrollment.Status);
        Assert.Equal("new-eligible", Assert.Single(offering.Enrolled).Id);
        Assert.Equal(new[] { "ineligible-1", "ineligible-2" },
            offering.Waitlist.Select(entry => entry.Learner.Id));
    }

    [Fact]
    public void Drop_RevalidatesEligibilityWhenWaitlistedLearnerBecomesIneligible()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("now-ineligible", true));
        service.Enroll(new Learner("eligible", true));
        var updateResult = service.UpdateWaitlistedLearnerEligibility("now-ineligible", false);

        var dropResult = service.Drop("enrolled");

        Assert.Equal(OperationStatus.EligibilityUpdated, updateResult.Status);
        Assert.Equal("eligible", dropResult.PromotedLearnerId);
        Assert.Equal("eligible", Assert.Single(offering.Enrolled).Id);
        Assert.Equal("now-ineligible", Assert.Single(offering.Waitlist).Learner.Id);
    }

    [Fact]
    public void Drop_RevalidatesEligibilityWhenWaitlistedLearnerBecomesEligible()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("now-eligible", true));
        var ineligibleUpdate = service.UpdateWaitlistedLearnerEligibility("now-eligible", false);
        var eligibleUpdate = service.UpdateWaitlistedLearnerEligibility("now-eligible", true);

        var dropResult = service.Drop("enrolled");

        Assert.Equal(OperationStatus.EligibilityUpdated, ineligibleUpdate.Status);
        Assert.Equal(OperationStatus.EligibilityUpdated, eligibleUpdate.Status);
        Assert.Equal("now-eligible", dropResult.PromotedLearnerId);
        Assert.Equal("now-eligible", Assert.Single(offering.Enrolled).Id);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Enroll_DuplicateRequestsCannotCreateDuplicatePromotionCandidates()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("waitlisted", true));

        var enrolledDuplicate = service.Enroll(new Learner("enrolled", true));
        var waitlistedDuplicate = service.Enroll(new Learner("waitlisted", true));
        var dropResult = service.Drop("enrolled");

        Assert.Equal(OperationStatus.AlreadyEnrolled, enrolledDuplicate.Status);
        Assert.Equal(OperationStatus.AlreadyWaitlisted, waitlistedDuplicate.Status);
        Assert.Equal("waitlisted", dropResult.PromotedLearnerId);
        Assert.Equal("waitlisted", Assert.Single(offering.Enrolled).Id);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void UpdateWaitlistedLearnerEligibility_ReturnsLearnerNotWaitlistedForOtherLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);

        var result = service.UpdateWaitlistedLearnerEligibility("not-waitlisted", true);

        Assert.Equal(OperationStatus.LearnerNotWaitlisted, result.Status);
        Assert.Empty(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }
}