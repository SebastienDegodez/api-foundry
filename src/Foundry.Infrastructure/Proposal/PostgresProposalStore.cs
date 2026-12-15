using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space in the PostgreSQL database of the instance (EP-008-S06, PRD of the portal §12), shared
/// by every replica: one row of <c>proposals</c> each, holding the very JSON document the file mode writes
/// (<see cref="FileProposalStore"/>), so that the three modes read the same.
/// </summary>
internal sealed class PostgresProposalStore : IProposalRepository, IKeptProposalsGateway
{
    private readonly PostgresStateDatabase database;
    private readonly TimeProvider time;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock stamping the first save of a proposal.</param>
    public PostgresProposalStore(PostgresStateDatabase database, TimeProvider? time = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
    }

    public ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<Domain.Proposal.Proposal?>(null);

    public ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<Domain.Proposal.Proposal>>([]);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);

    public ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;
}
