using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>What the creation of a personal token reads and writes of those of its person (A6.1): their tokens, and what was last read of them.</summary>
public interface ICreatedTokens
{
    /// <summary>The tokens this person already has (<see cref="IPersonalTokenRepository.OfAsync"/>).</summary>
    Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken);

    /// <summary>Keeps this reading, unless a more recent one is kept (<see cref="IPersonReadingsGateway.KeepAsync"/>).</summary>
    Task KeepAsync(PersonReading reading, CancellationToken cancellationToken);

    /// <summary>Adds this token (<see cref="IPersonalTokenRepository.AddAsync"/>).</summary>
    Task AddAsync(PersonalToken token, CancellationToken cancellationToken);
}
