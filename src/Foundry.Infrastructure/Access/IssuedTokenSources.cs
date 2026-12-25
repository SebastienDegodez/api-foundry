using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>Forwards what the lists of the administrators read to the port that holds it: it decides nothing.</summary>
internal sealed class IssuedTokenSources(IPersonalTokenRepository tokens, ITokenUsesGateway uses, IPersonReadingsGateway readings) : IIssuedTokenSources
{
    public Task<IReadOnlyList<PersonalToken>> TokensAsync(CancellationToken cancellationToken) => tokens.AllAsync(cancellationToken);

    public Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastUsesOfAsync(IReadOnlyCollection<TokenFingerprint> fingerprints, CancellationToken cancellationToken) =>
        uses.LastOfAsync(fingerprints, cancellationToken);

    public Task<PersonReading?> LastReadingOfAsync(PersonId person, CancellationToken cancellationToken) => readings.FindAsync(person, cancellationToken);
}
