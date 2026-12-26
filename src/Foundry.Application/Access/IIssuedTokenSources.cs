using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>What the lists of the personal tokens read (A6.4): the personal tokens, when each last served, and what was last read of its person.</summary>
public interface IIssuedTokenSources
{
    /// <summary>Every token of the instance (<see cref="IPersonalTokenRepository.AllAsync"/>).</summary>
    Task<IReadOnlyList<PersonalToken>> TokensAsync(CancellationToken cancellationToken);

    /// <summary>The tokens this person created (<see cref="IPersonalTokenRepository.OfAsync"/>).</summary>
    Task<IReadOnlyList<PersonalToken>> TokensOfAsync(PersonId person, CancellationToken cancellationToken);

    /// <summary>The last use of these tokens (<see cref="ITokenUsesGateway.LastOfAsync"/>).</summary>
    Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastUsesOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken);

    /// <summary>The last reading of this person (<see cref="IPersonReadingsGateway.FindAsync"/>).</summary>
    Task<PersonReading?> LastReadingOfAsync(PersonId person, CancellationToken cancellationToken);
}
