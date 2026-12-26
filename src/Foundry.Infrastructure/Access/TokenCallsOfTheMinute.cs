using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls of the personal tokens on this replica in the current minute of the clock (NFR-A04), in memory: another replica counts its own, and
/// a restart forgets them. A new minute drops the former one whole, and a call given back leaves nothing, so that it never holds more than
/// the tokens Foundry accepted within one minute and those it is reading.
/// </summary>
internal sealed class TokenCallsOfTheMinute : ITokenCallsGateway
{
    private readonly Lock counting = new();
    private ClockMinute minute = ClockMinute.At(DateTimeOffset.MinValue);
    private Dictionary<TokenFingerprint, int> made = [];

    public void Count(TokenCall call)
    {
        lock (counting)
        {
            TurnTo(ClockMinute.At(call.At));
            made[call.Token] = new TokenCalls(minute, made.GetValueOrDefault(call.Token)).WithOneMoreAt(call.At).Made;
        }
    }

    public void GiveBack(TokenCall call)
    {
        lock (counting)
        {
            if (minute != ClockMinute.At(call.At))
            {
                return;
            }

            var left = made.GetValueOrDefault(call.Token) - 1;
            if (left > 0)
            {
                made[call.Token] = left;
                return;
            }

            made.Remove(call.Token);
        }
    }

    /// <summary>Only a later minute forgets the calls: a clock that steps back gives none back.</summary>
    private void TurnTo(ClockMinute now)
    {
        if (now.Follows(minute))
        {
            made = [];
        }

        minute = minute.OnceTheClockSays(now);
    }
}
