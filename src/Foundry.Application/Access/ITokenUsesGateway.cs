using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the last use of each personal token (A6.4), told within <see cref="TokenUse.Precision"/>. It is no part of the token: a use lost
/// changes nothing of what the token gives.
/// </summary>
public interface ITokenUsesGateway
{
    /// <summary>Keeps this use, unless the one kept, by any replica, is recent enough (<see cref="TokenUse.Replaces"/>).</summary>
    Task KeepAsync(TokenUse use, CancellationToken cancellationToken);

    /// <summary>
    /// The last use kept of these tokens: a token of which none was kept is left out, one whose use cannot be read has no instant. It never
    /// fails for a use: the list of the tokens, and their revocation, do not depend on it.
    /// </summary>
    Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken);
}
