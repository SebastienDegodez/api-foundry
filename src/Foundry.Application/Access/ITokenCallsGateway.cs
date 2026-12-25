using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the calls of each personal token this replica accepted in the current minute of the clock (NFR-A04), which the entry point asks and
/// counts beside <see cref="IdentifyTokenBearerUseCase"/>. Each replica counts its own, and only for tokens Foundry recognised: one nobody
/// created is never counted.
/// </summary>
public interface ITokenCallsGateway
{
    /// <summary>The calls of this token accepted so far in the current minute.</summary>
    TokenCalls Of(TokenFingerprint token);

    /// <summary>Counts one more, in one step whatever the calls at once, and gives those counted before it.</summary>
    TokenCalls Count(TokenFingerprint token);
}
