namespace Kolinsky.Core;

/// <summary>
/// Keeps the app polite with the free page: a short wait between images
/// and a cap on how many images can be made in one hour.
/// </summary>
public sealed class RequestThrottle
{
    private readonly Func<DateTimeOffset> _now;
    private readonly Queue<DateTimeOffset> _recent = new();
    private DateTimeOffset? _last;

    public RequestThrottle(TimeSpan minInterval, int maxPerHour, Func<DateTimeOffset>? clock = null)
    {
        if (minInterval < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(minInterval));
        if (maxPerHour < 1) throw new ArgumentOutOfRangeException(nameof(maxPerHour));
        MinInterval = minInterval;
        MaxPerHour = maxPerHour;
        _now = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public TimeSpan MinInterval { get; set; }
    public int MaxPerHour { get; set; }

    /// <summary>How long until the next request is allowed. Zero means "go now".</summary>
    public TimeSpan TimeUntilAllowed()
    {
        var now = _now();
        Trim(now);
        var wait = TimeSpan.Zero;
        if (_last is DateTimeOffset last)
        {
            var sinceLast = now - last;
            if (sinceLast < MinInterval) wait = MinInterval - sinceLast;
        }
        if (_recent.Count >= MaxPerHour)
        {
            var untilSlot = _recent.Peek() + TimeSpan.FromHours(1) - now;
            if (untilSlot > wait) wait = untilSlot;
        }
        return wait;
    }

    public int UsedThisHour
    {
        get { Trim(_now()); return _recent.Count; }
    }

    /// <summary>Records a request. Call only when <see cref="TimeUntilAllowed"/> is zero.</summary>
    public void Record()
    {
        var now = _now();
        Trim(now);
        _recent.Enqueue(now);
        _last = now;
    }

    private void Trim(DateTimeOffset now)
    {
        while (_recent.Count > 0 && now - _recent.Peek() >= TimeSpan.FromHours(1))
            _recent.Dequeue();
    }
}
