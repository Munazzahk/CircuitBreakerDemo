
namespace Resilience.Api.Resilience;

public class CircuitBreaker
{
    private readonly object _lock = new();

    private int _failureCount;
    private readonly int _failureThreshold = 2;
    private readonly TimeSpan _openDuration =
        TimeSpan.FromSeconds(15);

    private DateTime? _openedAt;
    private bool _halfOpenTrialInProgress;

    public string State
    {
        get
        {
            lock (_lock)
            {
                if (_openedAt == null)
                    return "Closed";

                if (DateTime.UtcNow - _openedAt.Value >= _openDuration)
                    return "Half-Open";

                return "Open";
            }
        }
    }

    public bool TryEnter()
    {
        lock (_lock)
        {
            if (_openedAt == null)
                return true;

            if (DateTime.UtcNow - _openedAt.Value < _openDuration)
                return false;

            if (_halfOpenTrialInProgress)
                return false;

            _halfOpenTrialInProgress = true;
            return true;
        }
    }

    public void RecordSuccess()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _openedAt = null;
            _halfOpenTrialInProgress = false;
        }
    }

    public void RecordFailure()
    {
        lock (_lock)
        {
            _failureCount++;
            _halfOpenTrialInProgress = false;

            if (_failureCount >= _failureThreshold)
                _openedAt = DateTime.UtcNow;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _failureCount = 0;
            _openedAt = null;
            _halfOpenTrialInProgress = false;
        }
    }
}
