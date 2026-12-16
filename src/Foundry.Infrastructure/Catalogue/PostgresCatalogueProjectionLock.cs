using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One pass of the catalogue projection at a time across every replica of an instance in <c>postgresql</c> mode (FR-101,
/// #618 design D5): the pass holds, on a connection of its own for its whole run, the advisory lock of the projection of the
/// database, taken without waiting; a replica that finds it held skips its pass, another replica is projecting the same
/// catalogue. The lock is released when the pass ends, and by PostgreSQL itself when the replica dies with its session. It
/// needs the session it was taken on: a pooler in transaction mode between Foundry and the database would break it.
/// </summary>
internal sealed class PostgresCatalogueProjectionLock(PostgresStateDatabase database) : ICatalogueProjectionLock
{
    private const string TryLockQuery = "SELECT pg_try_advisory_lock(@kind, 0)";
    private const string UnlockQuery = "SELECT pg_advisory_unlock(@kind, 0)";

    /// <summary>How long the release of the lock waits on the database once the pass ended.</summary>
    private static readonly TimeSpan ReleaseWait = TimeSpan.FromSeconds(5);

    public async Task<bool> AloneAsync(Func<CancellationToken, Task> pass, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pass);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var taken = await PostgresStateDatabase.RowsAsync(connection, null, TryLockQuery, row => row.GetBoolean(0), cancellationToken,
            ("@kind", PostgresLockKinds.CatalogueProjection)).ConfigureAwait(false);
        if (!taken[0])
        {
            return false;
        }

        try
        {
            await pass(cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            await ReleaseAsync(connection).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Releases the lock whatever the pass did, even once the host stops: the token of the pass may be cancelled already, so
    /// the release waits on its own bound. A release that fails never hides the outcome of the pass: closing the connection
    /// ends the session, and PostgreSQL releases the lock with it.
    /// </summary>
    private static async Task ReleaseAsync(Npgsql.NpgsqlConnection connection)
    {
        using var release = new CancellationTokenSource(ReleaseWait);
        try
        {
            await PostgresStateDatabase.RowsAsync(connection, null, UnlockQuery, row => row.GetBoolean(0), release.Token,
                ("@kind", PostgresLockKinds.CatalogueProjection)).ConfigureAwait(false);
        }
        catch (Exception unreleased) when (unreleased is OperationCanceledException or System.Data.Common.DbException or TimeoutException)
        {
            // The session's end releases it.
        }
    }
}
