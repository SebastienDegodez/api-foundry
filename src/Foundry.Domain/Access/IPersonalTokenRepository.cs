namespace Foundry.Domain.Access;

/// <summary>The personal tokens of the instance (A6.3), known by their fingerprint alone.</summary>
public interface IPersonalTokenRepository
{
    Task AddAsync(PersonalToken token, CancellationToken cancellationToken);

    /// <summary>The token of this fingerprint; none when nobody created it.</summary>
    Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken);

    /// <summary>The token of this identifier; none when nobody created it.</summary>
    Task<PersonalToken?> FindAsync(PersonalTokenId id, CancellationToken cancellationToken);

    /// <summary>The tokens this person created, in the order they did, the expired and the revoked ones included.</summary>
    Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken);

    /// <summary>Every token of the instance, in the order they were created, the expired and the revoked ones included.</summary>
    Task<IReadOnlyList<PersonalToken>> AllAsync(CancellationToken cancellationToken);

    /// <summary>Keeps the revocation of this token, which every replica reads at its next call; one already kept stays as it is.</summary>
    Task SaveAsync(PersonalToken revoked, CancellationToken cancellationToken);
}
