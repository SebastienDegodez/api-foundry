using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the personal tokens this replica accepted in the current minute of the clock (NFR-A04), in memory: another replica counts its own,
/// and a restart forgets them. A new minute drops the former one whole, so that it never holds more than the tokens Foundry recognised
/// within one minute.
/// </summary>
internal sealed class TokenCallsOfTheMinute(TimeProvider clock) : ITokenCallsGateway
{
    private readonly Lock counting = new();
    private ClockMinute minute = ClockMinute.At(DateTimeOffset.MinValue);
    private Dictionary<TokenFingerprint, int> accepted = [];

    public TokenCalls Of(TokenFingerprint token)
    {
        lock (counting)
        {
            return new TokenCalls(InTheMinute().GetValueOrDefault(token));
        }
    }

    public TokenCalls Count(TokenFingerprint token)
    {
        lock (counting)
        {
            var calls = InTheMinute();
            var before = calls.GetValueOrDefault(token);
            calls[token] = before + 1;
            return new TokenCalls(before);
        }
    }

    /// <summary>The counts of the minute it is; the clock is read under the lock, so that no late call brings a former minute back.</summary>
    private Dictionary<TokenFingerprint, int> InTheMinute()
    {
        var now = ClockMinute.At(clock.GetUtcNow());
        if (now != minute)
        {
            (minute, accepted) = (now, []);
        }

        return accepted;
    }
}
