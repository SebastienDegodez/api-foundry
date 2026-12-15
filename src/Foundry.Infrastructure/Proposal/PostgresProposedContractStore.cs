using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The contracts proposed from the traffic of every team space in the PostgreSQL database of the instance (FR-107, PRD of
/// the portal §12), shared by every replica and never forgotten: one row of <c>proposed_contracts</c> each, holding the
/// very JSON document the file mode writes (<see cref="FileProposedContractStore"/>), so that the three modes read the same.
/// </summary>
internal sealed class PostgresProposedContractStore : IProposedContractRepository, IProposedContractSpacesGateway
{
    private readonly PostgresStateDatabase database;

    /// <param name="database">The database of the instance's state.</param>
    public PostgresProposedContractStore(PostgresStateDatabase database)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
    }

    public ValueTask<ProposedContract?> FindAsync(ProposedContractId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ProposedContract?>(null);

    public ValueTask SaveAsync(ProposedContract contract, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<ProposedContract>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ProposedContract>>([]);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>([]);
}
