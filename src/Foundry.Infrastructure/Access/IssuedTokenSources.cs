using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>Forwards what the lists of the personal tokens read to the port that holds it: it decides nothing.</summary>
internal sealed class IssuedTokenSources(IPersonalTokenRepository repository, ITokenUsesGateway uses, IPersonReadingsGateway readings) : IIssuedTokenSources
{
    public Task<IReadOnlyList<PersonalToken>> TokensAsync(CancellationToken cancellationToken) => repository.AllAsync(cancellationToken);

    public Task<IReadOnlyList<PersonalToken>> TokensOfAsync(PersonId person, CancellationToken cancellationToken) => repository.OfAsync(person, cancellationToken);

    public Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastUsesOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken) =>
        uses.LastOfAsync(tokens, cancellationToken);

    public Task<PersonReading?> LastReadingOfAsync(PersonId person, CancellationToken cancellationToken) => readings.FindAsync(person, cancellationToken);
}
