using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Npgsql;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The locks of the proposals, held against the other replicas that share the PostgreSQL database too, by an advisory lock of a transaction of its own
/// that writes nothing: its end releases the lock, and so does the end of its session when the replica dies.
/// </summary>
internal sealed class PostgresProposalLocks(PostgresStateDatabase database) : ProposalLocks
{
    protected override async Task<IAsyncDisposable?> HoldAsync(ProposalId proposal, TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.AutomaticMerges, teamSpace.Value + "\n" + proposal.Value, cancellationToken, ReplicaPatience).ConfigureAwait(false);
            return new Held(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private sealed class Held(NpgsqlConnection connection, NpgsqlTransaction transaction) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}
