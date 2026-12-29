namespace CourseRegistration.Core.Models;

public sealed class CourseOffering
{
    private readonly object _synchronizationLock = new();
    private readonly List<Learner> _enrolled = [];
    private readonly List<WaitlistEntry> _waitlist = [];

    public CourseOffering(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    internal object SynchronizationLock => _synchronizationLock;

    public IReadOnlyList<Learner> Enrolled
    {
        get
        {
            lock (_synchronizationLock)
            {
                return Array.AsReadOnly(_enrolled.ToArray());
            }
        }
    }

    public IReadOnlyList<WaitlistEntry> Waitlist
    {
        get
        {
            lock (_synchronizationLock)
            {
                return Array.AsReadOnly(_waitlist.ToArray());
            }
        }
    }

    internal void AddEnrolledLearner(Learner learner)
    {
        ArgumentNullException.ThrowIfNull(learner);

        lock (_synchronizationLock)
        {
            if (_enrolled.Count >= Capacity)
            {
                throw new InvalidOperationException("The course offering is at capacity.");
            }

            if (IsLearnerEnrolled(learner.Id) || IsLearnerWaitlisted(learner.Id))
            {
                throw new InvalidOperationException("The learner already has a registration state for this offering.");
            }

            _enrolled.Add(learner);
        }
    }

    internal bool RemoveEnrolledLearner(string learnerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(learnerId);

        lock (_synchronizationLock)
        {
            var index = _enrolled.FindIndex(learner => learner.Id == learnerId);
            if (index < 0)
            {
                return false;
            }

            _enrolled.RemoveAt(index);
            return true;
        }
    }

    internal void AddWaitlistEntry(WaitlistEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (_synchronizationLock)
        {
            if (IsLearnerEnrolled(entry.Learner.Id) || IsLearnerWaitlisted(entry.Learner.Id))
            {
                throw new InvalidOperationException("The learner already has a registration state for this offering.");
            }

            _waitlist.Add(entry);
        }
    }

    internal bool RemoveWaitlistEntry(string learnerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(learnerId);

        lock (_synchronizationLock)
        {
            var index = _waitlist.FindIndex(entry => entry.Learner.Id == learnerId);
            if (index < 0)
            {
                return false;
            }

            _waitlist.RemoveAt(index);
            return true;
        }
    }

    internal bool TryPromoteWaitlistedLearner(string learnerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(learnerId);

        lock (_synchronizationLock)
        {
            var index = _waitlist.FindIndex(entry => entry.Learner.Id == learnerId);
            if (index < 0)
            {
                return false;
            }

            var learner = _waitlist[index].Learner;
            if (!learner.MeetsPrerequisites || _enrolled.Count >= Capacity || IsLearnerEnrolled(learnerId))
            {
                return false;
            }

            _enrolled.Add(learner);
            _waitlist.RemoveAt(index);
            return true;
        }
    }

    private bool IsLearnerEnrolled(string learnerId) =>
        _enrolled.Exists(learner => learner.Id == learnerId);

    private bool IsLearnerWaitlisted(string learnerId) =>
        _waitlist.Exists(entry => entry.Learner.Id == learnerId);
}