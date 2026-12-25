using System.Globalization;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The last uses of the personal tokens in the database of the instance's state, SQLite or PostgreSQL (A6.4): the instant beside each token
/// of <c>personal_tokens</c>. The statement itself compares the instants, so that the replicas write once an hour together.
/// </summary>
internal sealed class DatabaseTokenUses(IStateDatabase database) : ITokenUseStore
{
    private const string Update = "UPDATE personal_tokens SET used_at = @used_at WHERE fingerprint = @fingerprint AND (used_at IS NULL OR used_at <= @outdated)";
    private const string Used = "SELECT fingerprint || ' ' || used_at FROM personal_tokens WHERE used_at IS NOT NULL";
    private const string OfOne = Used + " AND fingerprint = @fingerprint";

    public async Task<DateTimeOffset?> KeepAsync(TokenUse use, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(use);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var written = await StateCommands.ExecuteAsync(connection, null, Update, cancellationToken,
            ("@used_at", use.At.ToUnixTimeMilliseconds()), ("@fingerprint", use.Token.Value), ("@outdated", use.Outdates.ToUnixTimeMilliseconds())).ConfigureAwait(false);
        return written > 0
            ? use.At
            : (await StateCommands.TextsAsync(connection, null, OfOne, cancellationToken, ("@fingerprint", use.Token.Value)).ConfigureAwait(false)).Select(row => (DateTimeOffset?)UseOf(row).At).SingleOrDefault();
    }

    public async Task<IReadOnlyDictionary<TokenFingerprint, DateTimeOffset>> LastOfAsync(IReadOnlyCollection<TokenFingerprint> tokens, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var asked = tokens.ToHashSet();
        return (await StateCommands.TextsAsync(connection, null, Used, cancellationToken).ConfigureAwait(false))
            .Select(UseOf).Where(use => asked.Contains(use.Token)).ToDictionary(use => use.Token, use => use.At);
    }

    private static TokenUse UseOf(string row)
    {
        var parts = row.Split(' ');
        return new TokenUse(new TokenFingerprint(parts[0]), DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(parts[1], CultureInfo.InvariantCulture)));
    }
}
