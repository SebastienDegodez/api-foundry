using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Security;

/// <summary>
/// Takes in a call made with a personal token: the call counts in its minute (NFR-A04), its bearer is recognised (A6.1), then its use is noted
/// once answered (A6.4). It counts before the storage is read, and is given back when the token is not accepted. The reading goes to its end
/// even when the caller leaves: Foundry would otherwise not know whether that call counts.
/// </summary>
internal sealed class TokenCallIntake(
    CountTokenCallUseCase count, IdentifyTokenBearerUseCase identify, GiveBackTokenCallUseCase giveBack, TokenUseRecorder uses, TimeProvider clock, IHostApplicationLifetime lifetime)
{
    /// <exception cref="TooManyTokenCallsException">The minute of this token is full.</exception>
    public async Task<TokenBearer> TakeAsync(HttpContext context, TokenFingerprint token)
    {
        var bearer = await RecogniseAsync(PassId.New(), new TokenCall(token, clock.GetUtcNow()));
        uses.NoteOnceAnswered(context, token);
        return bearer;
    }

    private async Task<TokenBearer> RecogniseAsync(PassId pass, TokenCall call)
    {
        count.Handle(new CountTokenCallCommand(pass, call));
        try
        {
            return await identify.HandleAsync(new IdentifyTokenBearerQuery(call.Token), lifetime.ApplicationStopping);
        }
        catch
        {
            giveBack.Handle(new GiveBackTokenCallCommand(pass, call));
            throw;
        }
    }
}
