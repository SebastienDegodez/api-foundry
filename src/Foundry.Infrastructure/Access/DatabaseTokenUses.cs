using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses of the personal tokens in the database of the instance's state, SQLite or PostgreSQL (A6.4): the instant beside each token
/// of <c>personal_tokens</c>, or in another table with the same two columns. The statement itself compares the instants, so that the replicas write once an hour together. What is no
/// instant, damaged by hand or by a restoration, tells no use, and the next one takes its place.
/// </summary>
internal sealed class DatabaseTokenUses(IStateDatabase database, string table = "personal_tokens") : ITokenUseStore
{
    private readonly string update = $"UPDATE {table} SET used_at = @used_at WHERE fingerprint = @fingerprint AND (used_at IS NULL OR used_at <= @outdated OR used_at > @last_instant)";
    private readonly string used = $"SELECT fingerprint || ' ' || used_at FROM {table} WHERE used_at IS NOT NULL";

    /// <summary>The tokens one statement asks for: both databases bound its parameters.</summary>
    private const int MostAsked = 500;

    /// <summary>The last instant there is. A text, which SQLite takes in a column of numbers, is greater than any number.</summary>
    private static readonly long LastInstant = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    public async Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(use);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var written = await StateCommands.ExecuteAsync(connection, null, update, cancellationToken,
            ("@used_at", use.At.ToUnixTimeMilliseconds()), ("@fingerprint", use.Token.Value), ("@outdated", use.Outdates.ToUnixTimeMilliseconds()), ("@last_instant", LastInstant)).ConfigureAwait(false);
        return written > 0
            ? use.At
            : (await StateCommands.TextsAsync(connection, null, used + " AND fingerprint = @fingerprint", cancellationToken, ("@fingerprint", use.Token.Value)).ConfigureAwait(false)).Select(row => UseOf(row).At).SingleOrDefault();
    }

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset?>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var uses = new Dictionary<TokenFingerprint, DateTimeOffset?>();
        foreach (var asked in tokens.Chunk(MostAsked))
        {
            var parameters = asked.Select((token, index) => (Name: $"@fingerprint{index}", Value: (object)token.Value)).ToArray();
            var those = $"{used} AND fingerprint IN ({string.Join(", ", parameters.Select(parameter => parameter.Name))})";
            foreach (var row in await StateCommands.TextsAsync(connection, null, those, cancellationToken, parameters).ConfigureAwait(false))
            {
                var (token, at) = UseOf(row);
                uses[token] = at;
            }
        }

        return uses;
    }

    /// <summary>The token of a row and its last use; no instant when the row holds none.</summary>
    private static (TokenFingerprint Token, DateTimeOffset? At) UseOf(string row)
    {
        var parts = row.Split(' ', 2);
        return (new TokenFingerprint(parts[0]),
            long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var instant) && instant <= LastInstant ? DateTimeOffset.FromUnixTimeMilliseconds(instant) : null);
    }
}
