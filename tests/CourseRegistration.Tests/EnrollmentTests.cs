using CourseRegistration.Core.Models;
using CourseRegistration.Core.Services;

namespace CourseRegistration.Tests;

public class EnrollmentTests
{
    [Fact]
    public void Enroll_EnrolsEligibleLearnerWhenCapacityIsAvailable()
    {
        var offering = new CourseOffering(2);
        var service = new EnrollmentService(offering);
        var learner = new Learner("learner-1", true);

        var result = service.Enroll(learner);

        Assert.Equal(OperationStatus.Enrolled, result.Status);
        Assert.Single(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
        Assert.Equal("learner-1", Assert.Single(offering.Enrolled).Id);
    }

    [Fact]
    public void Enroll_SucceedsWhenTakingLastAvailableSeat()
    {
        var offering = new CourseOffering(2);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("learner-1", true));

        var result = service.Enroll(new Learner("learner-2", true));

        Assert.Equal(OperationStatus.Enrolled, result.Status);
        Assert.Equal(2, offering.Enrolled.Count);
        Assert.Empty(offering.Waitlist);
        Assert.Contains(offering.Enrolled, learner => learner.Id == "learner-2");
        Assert.True(offering.Enrolled.Count <= offering.Capacity);
    }

    [Fact]
    public void Enroll_AddsEligibleLearnerToWaitlistWhenOfferingIsFull()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));

        var result = service.Enroll(new Learner("waitlisted", true));

        Assert.Equal(OperationStatus.AddedToWaitlist, result.Status);
        Assert.Single(offering.Enrolled);
        Assert.Equal("waitlisted", Assert.Single(offering.Waitlist).Learner.Id);
    }

    [Fact]
    public void Enroll_RejectsLearnerWithoutPrerequisitesWhenCapacityIsAvailable()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);

        var result = service.Enroll(new Learner("ineligible", false));

        Assert.Equal(OperationStatus.PrerequisiteNotMet, result.Status);
        Assert.Empty(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Enroll_RejectsLearnerWithoutPrerequisitesWhenOfferingIsFull()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));

        var result = service.Enroll(new Learner("ineligible", false));

        Assert.Equal(OperationStatus.PrerequisiteNotMet, result.Status);
        Assert.Single(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Enroll_RejectsDuplicateEnrollmentRequest()
    {
        var offering = new CourseOffering(2);
        var service = new EnrollmentService(offering);
        var learner = new Learner("learner-1", true);
        service.Enroll(learner);

        var result = service.Enroll(learner);

        Assert.Equal(OperationStatus.AlreadyEnrolled, result.Status);
        Assert.Single(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Enroll_RejectsDuplicateLearnerIdFromDifferentInstance()
    {
        var offering = new CourseOffering(2);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("same-id", true));

        var result = service.Enroll(new Learner("same-id", true));

        Assert.Equal(OperationStatus.AlreadyEnrolled, result.Status);
        Assert.Single(offering.Enrolled);
        Assert.Equal("same-id", Assert.Single(offering.Enrolled).Id);
    }

    [Fact]
    public void Enroll_RejectsDuplicateWaitlistRequestByLearnerId()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("waitlisted", true));

        var result = service.Enroll(new Learner("waitlisted", true));

        Assert.Equal(OperationStatus.AlreadyWaitlisted, result.Status);
        Assert.Single(offering.Waitlist);
        Assert.Equal("waitlisted", Assert.Single(offering.Waitlist).Learner.Id);
    }

    [Fact]
    public void Enroll_ReturnsInvalidRequestForNullLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);

        var result = service.Enroll(null!);

        Assert.Equal(OperationStatus.InvalidRequest, result.Status);
        Assert.Empty(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CourseOffering_RejectsNonPositiveCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseOffering(capacity));
    }
}