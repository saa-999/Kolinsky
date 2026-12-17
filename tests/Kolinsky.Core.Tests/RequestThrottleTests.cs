using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class RequestThrottleTests
{
    private DateTimeOffset _now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private RequestThrottle Make(int seconds, int perHour) =>
        new(TimeSpan.FromSeconds(seconds), perHour, () => _now);

    [Fact]
    public void First_request_can_go_now()
    {
        Assert.Equal(TimeSpan.Zero, Make(8, 10).TimeUntilAllowed());
    }

    [Fact]
    public void Waits_between_requests()
    {
        var t = Make(8, 10);
        t.Record();
        _now = _now.AddSeconds(3);
        Assert.Equal(TimeSpan.FromSeconds(5), t.TimeUntilAllowed());
        _now = _now.AddSeconds(5);
        Assert.Equal(TimeSpan.Zero, t.TimeUntilAllowed());
    }

    [Fact]
    public void Hourly_cap_holds_until_oldest_request_is_an_hour_old()
    {
        var t = Make(1, 3);
        for (var i = 0; i < 3; i++)
        {
            t.Record();
            _now = _now.AddMinutes(1);
        }
        Assert.Equal(3, t.UsedThisHour);
        // Oldest was 3 minutes ago, so the next slot opens in 57 minutes.
        Assert.Equal(TimeSpan.FromMinutes(57), t.TimeUntilAllowed());
        _now = _now.AddMinutes(57);
        Assert.Equal(TimeSpan.Zero, t.TimeUntilAllowed());
        Assert.Equal(2, t.UsedThisHour);
    }
}
