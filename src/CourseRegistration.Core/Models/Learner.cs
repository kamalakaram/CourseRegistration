namespace CourseRegistration.Core.Models;

public sealed class Learner
{
    public Learner(string id, bool meetsPrerequisites)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        Id = id;
        MeetsPrerequisites = meetsPrerequisites;
    }

    public string Id { get; }

    public bool MeetsPrerequisites { get; private set; }

    internal void UpdatePrerequisiteEligibility(bool meetsPrerequisites)
    {
        MeetsPrerequisites = meetsPrerequisites;
    }
}