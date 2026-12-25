using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// One pass of the catalogue projection per interval for every replica of an instance in <c>postgresql</c> mode (FR-101,
/// #618 Q1, decided 2026-12-15): time is cut, from the epoch, into intervals of the projection
/// (<c>foundry.catalogue.projection-interval</c>), read on the clock of the database so that the replicas share it; the first
/// pass of an interval takes it in its row of <c>catalogue_passes</c>, in one statement, and the passes of the other
/// replicas within that interval are skipped. Each replica's timer ticks once per interval, so every interval keeps one
/// pass; the start of a replica forces none when its interval already had one. The slot is claimed before the pass runs: a
/// pass that fails, or a replica that dies during it, leaves its interval without a catalogue, the last one served until the
/// next interval (Q1: one pass per interval, not one success). With no interval of a whole millisecond (the projection off),
/// every pass runs. The passes of the mocks of the partners claim theirs the same way, in a row of their own.
/// </summary>
internal sealed class PostgresCatalogueProjectionSlots(PostgresStateDatabase database, TimeSpan interval, int row = 1) : ICatalogueProjectionSlots
{
    private const string ClaimQuery =
        "INSERT INTO catalogue_passes (id, slot) VALUES (@row, floor(extract(epoch FROM clock_timestamp()) * 1000 / @interval)::bigint) "
        + "ON CONFLICT (id) DO UPDATE SET slot = excluded.slot WHERE catalogue_passes.slot < excluded.slot";

    public async Task<bool> TryClaimAsync(CancellationToken cancellationToken)
    {
        if (interval < TimeSpan.FromMilliseconds(1))
        {
            return true;
        }

        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await PostgresStateDatabase.ExecuteAsync(connection, ClaimQuery, cancellationToken,
            ("@interval", (long)interval.TotalMilliseconds), ("@row", row)).ConfigureAwait(false) == 1;
    }
}
