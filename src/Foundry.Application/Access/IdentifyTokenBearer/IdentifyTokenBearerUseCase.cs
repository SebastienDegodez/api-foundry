using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="IdentifyTokenBearerQuery"/> (A6.1): the person of the token as they were last read, and what the token limits them to,
/// asked at every call. It decides no right: <see cref="IUserAuthorization"/> does, from this caller. A token nobody created is
/// refused with <see cref="PersonalTokenRefusedException"/>, one revoked with <see cref="PersonalTokenRevokedException"/>, one whose last day is over with
/// <see cref="PersonalTokenExpiredException"/>.
/// </summary>
public sealed class IdentifyTokenBearerUseCase(IPersonalTokenRepository tokens, IPersonReadingsGateway readings, ITokenCallsGateway calls, TimeProvider clock)
{
    public async Task<TokenBearer> HandleAsync(IdentifyTokenBearerQuery query, CancellationToken cancellationToken)
    {
        _ = calls;
        var token = await tokens.FindAsync(query.Fingerprint, cancellationToken) ?? throw new PersonalTokenRefusedException();
        var reading = await readings.FindAsync(token.Grant.Label.Person, cancellationToken) ?? throw new PersonalTokenRefusedException();
        return token.CarriedBy(reading.Person, clock.GetUtcNow());
    }
}
