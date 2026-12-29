using CourseRegistration.Core.Models;
using CourseRegistration.Core.Services;

namespace CourseRegistration.Tests;

public class ConcurrencyTests
{
    [Fact]
    public async Task Enroll_ConcurrentRequestsForLastSeatEnrollOneAndWaitlistTheRest()
    {
        var offering = new CourseOffering(1);
        var service = new EnrollmentService(offering);
        var learners = Enumerable.Range(1, 5)
            .Select(index => new Learner($"learner-{index}", true))
            .ToArray();
        using var ready = new CountdownEvent(learners.Length);
        using var start = new ManualResetEventSlim(false);

        var enrollmentTasks = learners.Select(learner =>
            Task.Factory.StartNew(
                () =>
                {
                    ready.Signal();
                    start.Wait();
                    return service.Enroll(learner);
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default)).ToArray();

        if (!ready.Wait(TimeSpan.FromSeconds(10)))
        {
            start.Set();

            Exception? workerException = null;
            try
            {
                await Task.WhenAll(enrollmentTasks);
            }
            catch (Exception exception)
            {
                workerException = exception;
            }

            var failureMessage = workerException is null
                ? "Enrollment workers did not become ready within 10 seconds."
                : $"Enrollment workers did not become ready within 10 seconds; a worker also failed: {workerException.Message}";
            Assert.Fail(failureMessage);
        }

        start.Set();
        var results = await Task.WhenAll(enrollmentTasks);

        Assert.Equal(1, results.Count(result => result.Status == OperationStatus.Enrolled));
        Assert.Equal(4, results.Count(result => result.Status == OperationStatus.AddedToWaitlist));
        Assert.All(results, result =>
            Assert.Contains(result.Status, new[] { OperationStatus.Enrolled, OperationStatus.AddedToWaitlist }));

        Assert.Single(offering.Enrolled);
        Assert.Equal(4, offering.Waitlist.Count);
        Assert.True(offering.Enrolled.Count <= offering.Capacity);

        var enrolledIds = offering.Enrolled.Select(learner => learner.Id).ToArray();
        var waitlistedIds = offering.Waitlist.Select(entry => entry.Learner.Id).ToArray();
        var allRegisteredIds = enrolledIds.Concat(waitlistedIds).ToArray();

        Assert.Equal(learners.Length, allRegisteredIds.Distinct().Count());
        Assert.Empty(enrolledIds.Intersect(waitlistedIds));
        Assert.Equal(learners.Select(learner => learner.Id).Order(), allRegisteredIds.Order());
    }
}