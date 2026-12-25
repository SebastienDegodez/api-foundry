using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Security;

/// <summary>
/// Takes in a call made with a personal token: its bearer is recognised (A6.1), the call counts in its minute (NFR-A04), then its use is noted
/// once answered (A6.4). A token nobody created, or refused, fills no count and has no last use, so that it takes nothing from another token
/// nor from the memory of the replica. One whose minute is full is refused before its storage is read: a script that insists costs less, not
/// more; it is refused again when it counts, as many calls may be recognised at once.
/// </summary>
internal sealed class TokenCallIntake(IdentifyTokenBearerUseCase identify, ITokenCallsGateway calls, TokenUseRecorder uses, TimeProvider clock)
{
    /// <exception cref="TooManyTokenCallsException">The minute of this token is full.</exception>
    public async Task<TokenBearer> TakeAsync(HttpContext context, TokenFingerprint token)
    {
        calls.Of(token).RequireRoomAt(clock.GetUtcNow());
        var bearer = await identify.HandleAsync(new IdentifyTokenBearerQuery(token), context.RequestAborted);
        calls.Count(token).RequireRoomAt(clock.GetUtcNow());
        uses.NoteOnceAnswered(context, token);
        return bearer;
    }
}
