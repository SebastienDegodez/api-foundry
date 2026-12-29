using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>The last activity of the agents in the database of the state (A6.10): one row of <c>agent_uses</c> each, there from its first call on.</summary>
internal sealed class DatabaseAgentUses(IStateDatabase database) : ITokenUseStore
{
    private const string Insert = "INSERT INTO agent_uses (fingerprint) VALUES (@fingerprint) ON CONFLICT (fingerprint) DO NOTHING";

    private readonly DatabaseTokenUses uses = new(database, "agent_uses");

    public async Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken)
    {
        await using (var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
        {
            await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken, ("@fingerprint", use.Token.Value)).ConfigureAwait(false);
        }

        return await uses.KeepAsync(use, cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken) =>
        uses.LastOfAsync(tokens, cancellationToken);
}
