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

    /// <summary>The last use kept of these tokens; a token of which none can be told is left out.</summary>
    Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken);
}
