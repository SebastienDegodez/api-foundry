using System.Collections.Concurrent;
using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses as the use cases reach them, whatever the storage (A6.4). This replica remembers the use the storage holds, its own or
/// that of another one, never the one it was refused: until an hour has passed it asks nothing more of it. A storage that does not
/// answer a list closes it as that of the tokens does.
/// </summary>
internal sealed class RememberedTokenUses(ITokenUseStore store) : ITokenUsesGateway
{
    private readonly ConcurrentDictionary<TokenFingerprint, DateTimeOffset> kept = new();

    public async Task KeepAsync(TokenUse use, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(use);
        if (!use.Replaces(kept.TryGetValue(use.Token, out var last) ? last : null))
        {
            return;
        }

        if (await store.KeepAsync(use, cancellationToken).ConfigureAwait(false) is { } now)
        {
            kept[use.Token] = now;
        }
    }

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        try
        {
            return await store.LastOfAsync(tokens, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DbException)
        {
            throw new PersonalTokensUnreadableException(error);
        }
    }
}
