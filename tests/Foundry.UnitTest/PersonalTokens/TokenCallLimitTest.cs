using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;

namespace Foundry.UnitTest.PersonalTokens;

/// <summary>
/// The limit of the calls of a personal token (NFR-A04), where the scenarios do not reach: the seconds told, the calls given back, and a
/// clock that steps back.
/// </summary>
public sealed class TokenCallLimitTest
{
    private static readonly TokenFingerprint Token = new("a1");
    private readonly TokenCallsOfTheMinute calls = new();

    [Theory]
    [InlineData("2027-01-02T10:15:00Z", 60)]
    [InlineData("2027-01-02T10:15:50Z", 10)]
    [InlineData("2027-01-02T10:15:58.5Z", 2)]
    [InlineData("2027-01-02T10:15:59.999Z", 1)]
    [InlineData("2027-01-02T11:45:30+01:30", 30)]
    public void A_token_that_waits_is_told_seconds_that_reach_the_next_minute(string instant, int seconds)
    {
        Fill(At(instant));

        Assert.Equal(seconds, SecondsToWaitAt(instant));
    }

    [Fact]
    public void A_call_given_back_makes_room_for_one_more_and_only_one()
    {
        var now = At("2027-01-02T10:15:40Z");
        Fill(now);

        calls.GiveBack(new TokenCall(Token, now));
        calls.Count(new TokenCall(Token, now));

        Assert.Equal(20, SecondsToWaitAt("2027-01-02T10:15:40Z"));
    }

    [Fact]
    public void A_call_given_back_once_its_minute_is_over_makes_no_room_in_the_next_one()
    {
        Fill(At("2027-01-02T10:16:00Z"));

        calls.GiveBack(new TokenCall(Token, At("2027-01-02T10:15:59Z")));

        Assert.Equal(60, SecondsToWaitAt("2027-01-02T10:16:00Z"));
    }

    [Fact]
    public void A_call_given_back_and_never_counted_makes_no_room()
    {
        var now = At("2027-01-02T10:15:40Z");
        calls.GiveBack(new TokenCall(Token, now));
        Fill(now);

        Assert.Equal(20, SecondsToWaitAt("2027-01-02T10:15:40Z"));
    }

    // The clock set right by an hour: the calls made still count, and the token waits for the next minute of the clock as it now is, not an hour.
    [Fact]
    public void A_clock_set_back_by_an_hour_gives_no_call_back_and_makes_nobody_wait_for_an_hour()
    {
        Fill(At("2027-01-02T10:15:40Z"));

        Assert.Equal(20, SecondsToWaitAt("2027-01-02T09:15:40Z"));
        calls.Count(new TokenCall(Token, At("2027-01-02T09:16:00Z")));
    }

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

    private void Fill(DateTimeOffset now)
    {
        for (var call = 0; call < 600; call++)
        {
            calls.Count(new TokenCall(Token, now));
        }
    }

    private int SecondsToWaitAt(string instant) => Assert.Throws<TooManyTokenCallsException>(() => calls.Count(new TokenCall(Token, At(instant)))).RetryAfterSeconds;
}
