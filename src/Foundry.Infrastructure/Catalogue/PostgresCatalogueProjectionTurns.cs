using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One pass of the catalogue projection per interval for every replica of an instance in <c>postgresql</c> mode (FR-101,
/// #618 Q1, decided 2026-12-15): time is cut, from the epoch, into intervals of the projection
/// (<c>foundry.catalogue.projection-interval</c>), read on the clock of the database so that the replicas share it; the first
/// pass of an interval takes it in the one row of <c>catalogue_passes</c>, in one statement, and the passes of the other
/// replicas within that interval are skipped. Each replica's timer ticks once per interval, so every interval keeps one
/// pass; the start of a replica forces none when its interval already had one. With no interval (the projection off), every
/// pass is the pass of its interval.
/// </summary>
internal sealed class PostgresCatalogueProjectionTurns(PostgresStateDatabase database, TimeSpan interval) : ICatalogueProjectionTurns
{
    private const string TakeQuery =
        "INSERT INTO catalogue_passes (id, slot) VALUES (1, floor(extract(epoch FROM clock_timestamp()) * 1000 / @interval)::bigint) "
        + "ON CONFLICT (id) DO UPDATE SET slot = excluded.slot WHERE catalogue_passes.slot < excluded.slot";

    public async Task<bool> TakeAsync(CancellationToken cancellationToken)
    {
        if (interval <= TimeSpan.Zero)
        {
            return true;
        }

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await PostgresStateDatabase.ExecuteAsync(connection, TakeQuery, cancellationToken,
            ("@interval", (long)interval.TotalMilliseconds)).ConfigureAwait(false) == 1;
    }
}
