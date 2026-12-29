using CourseRegistration.Core.Models;
using CourseRegistration.Core.Services;

namespace CourseRegistration.Tests;

public class DropTests
{
    [Fact]
    public void Drop_RemovesEnrolledLearner()
    {
        var offering = new CourseOffering(2);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("learner-1", true));

        var result = service.Drop("learner-1");

        Assert.Equal(OperationStatus.Dropped, result.Status);
        Assert.Empty(offering.Enrolled);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Drop_LeavesSeatAvailableWhenWaitlistIsEmpty()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("learner-1", true));

        var result = service.Drop("learner-1");
        var nextEnrollment = service.Enroll(new Learner("learner-2", true));

        Assert.Equal(OperationStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        Assert.Equal(OperationStatus.Enrolled, nextEnrollment.Status);
        Assert.Equal("learner-2", Assert.Single(offering.Enrolled).Id);
        Assert.True(offering.Enrolled.Count <= offering.Capacity);
    }

    [Fact]
    public void Drop_ReturnsLearnerNotEnrolledForUnknownLearner()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);

        var result = service.Drop("unknown");

        Assert.Equal(OperationStatus.LearnerNotEnrolled, result.Status);
        Assert.Empty(offering.Enrolled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void Drop_ReturnsInvalidRequestForEmptyOrWhitespaceId(string? learnerId)
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);

        var result = service.Drop(learnerId!);

        Assert.Equal(OperationStatus.InvalidRequest, result.Status);
        Assert.Empty(offering.Enrolled);
    }

    [Fact]
    public void Drop_ReturnsLearnerNotEnrolledWhenRepeated()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("learner-1", true));
        service.Drop("learner-1");

        var repeatedResult = service.Drop("learner-1");

        Assert.Equal(OperationStatus.LearnerNotEnrolled, repeatedResult.Status);
        Assert.Empty(offering.Enrolled);
    }

    [Fact]
    public void Drop_DoesNotAffectOtherEnrolledLearners()
    {
        var offering = new CourseOffering(3);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("learner-1", true));
        service.Enroll(new Learner("learner-2", true));

        var result = service.Drop("learner-1");

        Assert.Equal(OperationStatus.Dropped, result.Status);
        Assert.Equal("learner-2", Assert.Single(offering.Enrolled).Id);
        Assert.Empty(offering.Waitlist);
    }

    [Fact]
    public void Drop_ReturnsPromotedLearnerIdWhenPromotionOccurs()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        service.Enroll(new Learner("enrolled", true));
        service.Enroll(new Learner("waitlisted", true));

        var result = service.Drop("enrolled");

        Assert.Equal(OperationStatus.Dropped, result.Status);
        Assert.Equal("waitlisted", result.PromotedLearnerId);
        Assert.Equal("waitlisted", Assert.Single(offering.Enrolled).Id);
        Assert.Empty(offering.Waitlist);
    }
}