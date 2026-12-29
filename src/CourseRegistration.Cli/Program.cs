using CourseRegistration.Core.Models;
using CourseRegistration.Core.Services;

var offering = new CourseOffering(capacity: 3);
var enrollmentService = new EnrollmentService(offering);
var learners = new[]
{
	new Learner("L001", meetsPrerequisites: true),
	new Learner("L002", meetsPrerequisites: true),
	new Learner("L003", meetsPrerequisites: true),
	new Learner("L004", meetsPrerequisites: true),
	new Learner("L005", meetsPrerequisites: true)
};

Console.WriteLine("Course registration demonstration");
Console.WriteLine($"Offering capacity: {offering.Capacity}");
Console.WriteLine();

Console.WriteLine("Enrollment requests:");
foreach (var learner in learners)
{
	var result = enrollmentService.Enroll(learner);
	Console.WriteLine($"{learner.Id}: {result.Status} - {result.Message}");
}

Console.WriteLine();
Console.WriteLine("Waitlist eligibility change:");
var eligibilityResult = enrollmentService.UpdateWaitlistedLearnerEligibility(
	"L004",
	meetsPrerequisites: false);
Console.WriteLine($"L004: {eligibilityResult.Status} - {eligibilityResult.Message}");
Console.WriteLine("L004 remains in its FIFO position; eligibility will be checked again during promotion.");

Console.WriteLine();
Console.WriteLine("Drop and promotion:");
var dropResult = enrollmentService.Drop("L001");
Console.WriteLine($"L001: {dropResult.Status} - {dropResult.Message}");
Console.WriteLine($"Promoted learner: {dropResult.PromotedLearnerId ?? "none"}");

Console.WriteLine();
Console.WriteLine("Final state:");
Console.WriteLine($"Enrolled ({offering.Enrolled.Count}/{offering.Capacity}): " +
	string.Join(", ", offering.Enrolled.Select(learner => learner.Id)));
Console.WriteLine("Waitlist (FIFO):");
foreach (var entry in offering.Waitlist)
{
	var eligibility = entry.Learner.MeetsPrerequisites ? "eligible" : "prerequisites not met";
	Console.WriteLine($"- {entry.Learner.Id} ({eligibility})");
}
