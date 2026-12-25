using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.UnitTest.ApiChanges;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The limit of the calls of a personal token (NFR-A04), where the scenarios do not reach: the seconds told, and the calls that were all
/// recognised before the first of them was counted.
/// </summary>
public sealed class TokenCallLimitTest
{
    private static readonly TokenFingerprint Token = new("a1");

    [Theory]
    [InlineData("2027-01-02T10:15:00Z", 60)]
    [InlineData("2027-01-02T10:15:50Z", 10)]
    [InlineData("2027-01-02T10:15:58.5Z", 2)]
    [InlineData("2027-01-02T10:15:59.999Z", 1)]
    [InlineData("2027-01-02T11:45:30+01:30", 30)]
    public void A_token_that_waits_is_told_seconds_that_reach_the_next_minute(string instant, int seconds)
    {
        var now = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        Assert.Equal(seconds, Assert.Throws<TooManyTokenCallsException>(() => new TokenCalls(TokenCalls.MostInAMinute).RequireRoomAt(now)).RetryAfterSeconds);
    }

    [Fact]
    public void The_call_past_the_limit_is_refused_when_it_counts_even_recognised_before_the_others_counted()
    {
        PassTime clock = new() { Now = new DateTimeOffset(2027, 1, 2, 10, 15, 40, TimeSpan.Zero) };
        TokenCallsOfTheMinute calls = new(clock);
        for (var call = 0; call < 600; call++)
        {
            calls.Count(Token).RequireRoomAt(clock.Now);
        }

        Assert.Throws<TooManyTokenCallsException>(() => calls.Count(Token).RequireRoomAt(clock.Now));
        clock.Now = clock.Now.AddSeconds(20);
        calls.Count(Token).RequireRoomAt(clock.Now);
        Assert.Equal(1, calls.Of(Token).Accepted);
    }
}
