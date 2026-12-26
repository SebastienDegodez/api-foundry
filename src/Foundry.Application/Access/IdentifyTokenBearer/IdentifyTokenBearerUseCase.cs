using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="IdentifyTokenBearerQuery"/> (A6.1): the person of the token as they were last read, and what the token limits them to, within what the instance allows,
/// asked at every call. It decides no right: <see cref="IUserAuthorization"/> does, from this caller. A token nobody created is
/// refused with <see cref="PersonalTokenRefusedException"/>, one revoked with <see cref="PersonalTokenRevokedException"/>, one whose last day is over with
/// <see cref="PersonalTokenExpiredException"/>, any while the administrators closed them with <see cref="PersonalTokensClosedException"/> (A6.2), one whose person has not signed in for too long with <see cref="PersonalTokenAsleepException"/> (A6.2).
/// </summary>
public sealed class IdentifyTokenBearerUseCase(IPersonalTokenRepository tokens, IPersonReadingsGateway readings, IKeptTokenPolicyGateway policies, TimeProvider clock)
{
    public async Task<TokenBearer> HandleAsync(IdentifyTokenBearerQuery query, CancellationToken cancellationToken)
    {
        var token = await tokens.FindAsync(query.Fingerprint, cancellationToken) ?? throw new PersonalTokenRefusedException();
        var reading = await readings.FindAsync(token.Grant.Label.Person, cancellationToken) ?? throw new PersonalTokenRefusedException();
        var policy = (await policies.ReadAsync(cancellationToken)).InForce();
        return token.CarriedBy(reading, policy, clock.GetUtcNow());
    }
}
