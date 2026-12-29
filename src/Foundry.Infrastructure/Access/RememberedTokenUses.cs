using System.Collections.Concurrent;
using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses as the use cases reach them, whatever the storage (A6.4). This replica remembers the use the storage holds, its own or
/// that of another one, never the one it was refused: until an hour has passed it asks nothing more of it. A use that cannot be read, or
/// a storage that does not answer, closes no list: these uses are told as unknown, and the operator reads it once.
/// </summary>
internal sealed class RememberedTokenUses(ITokenUseStore store, Action<string>? tell = null, string whose = "a personal token") : ITokenUsesGateway
{
    private const string Storage = "the storage of the last uses";

    private readonly ConcurrentDictionary<TokenFingerprint, DateTimeOffset> kept = new();
    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, $"The last use of {whose} is shown as unknown");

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

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        try
        {
            var last = await store.LastOfAsync(tokens, cancellationToken).ConfigureAwait(false);
            unread.Forget(Storage);
            Tell(last);
            return last;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or DbException)
        {
            unread.Tell(Storage, error.Message);
            return tokens.Distinct().ToDictionary(token => token, _ => (DateTimeOffset?)null);
        }
    }

    private void Tell(IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?> uses)
    {
        foreach (var (token, last) in uses)
        {
            var place = $"the one of the fingerprint {token.Value}";
            if (last is null)
            {
                unread.Tell(place, "it is damaged, or cannot be opened");
                continue;
            }

            unread.Forget(place);
        }
    }
}
