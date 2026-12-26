namespace Foundry.Domain.Access;

/// <summary>The personal tokens of the instance (A6.3), known by their fingerprint alone.</summary>
public interface IPersonalTokenRepository
{
    Task AddAsync(PersonalToken token, CancellationToken cancellationToken);

    /// <summary>The token of this fingerprint; none when nobody created it.</summary>
    Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken);

    /// <summary>The tokens this person created, in the order they did, the expired ones included.</summary>
    Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken);
}
