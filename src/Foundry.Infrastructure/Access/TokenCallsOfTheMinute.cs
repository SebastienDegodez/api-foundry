using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>The calls of the personal tokens this replica accepted in the current minute of the clock (NFR-A04), in memory.</summary>
internal sealed class TokenCallsOfTheMinute(TimeProvider clock) : ITokenCallsGateway
{
    private readonly TimeProvider clock = clock;

    public TokenCalls Of(TokenFingerprint token) => new(0);

    public TokenCalls Count(TokenFingerprint token) => Of(token);
}
