using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>Where the last use of each personal token is kept (A6.4), in files or in the database of the state.</summary>
internal interface ITokenUseStore
{
    /// <summary>Keeps this use in place of one it <see cref="TokenUse.Replaces"/>, in one step for every replica, and gives the use now kept; none for a token the store does not hold.</summary>
    Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken);

    /// <summary>The last use kept of these tokens, without an instant for one that cannot be read: it hides none of the others.</summary>
    Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken);
}
