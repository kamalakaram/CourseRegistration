namespace CourseRegistration.Core.Models;

public sealed class WaitlistEntry
{
    public WaitlistEntry(Learner learner)
    {
        ArgumentNullException.ThrowIfNull(learner);

        Learner = learner;
    }

    public Learner Learner { get; }
}