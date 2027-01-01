using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// In-memory proposal store of the acceptance tests (internal gateway, in-memory by policy). It is also the unit of work
/// of the submission. As the file store, it keeps what a proposal records (<see cref="ProposalRecall"/>), never the
/// object itself: a change a use case does not commit is lost, and a scenario reads only what was saved.
/// </summary>
internal sealed class InMemoryProposalRepository : IProposalRepository, IUnitOfWork
{
    private readonly List<Foundry.Domain.Proposal.Proposal> proposals = [];
    public Foundry.Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) =>
        proposals.Where(proposal => proposal.IsIdentifiedBy(id, teamSpaceId)).Select(Copy).FirstOrDefault();

    public void Save(Foundry.Domain.Proposal.Proposal proposal)
    {
        proposals.RemoveAll(stored => stored.SharesIdentityWith(proposal));
        proposals.Add(Copy(proposal));
    }

    /// <summary>The proposal past its retention, as the purge leaves the store.</summary>
    public void Forget(ProposalId id, TeamSpaceId teamSpaceId) => proposals.RemoveAll(stored => stored.IsIdentifiedBy(id, teamSpaceId));

    public IReadOnlyList<Foundry.Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) =>
        [.. proposals.Where(proposal => proposal.BelongsTo(teamSpaceId)).Select(Copy)];

    public ValueTask<Foundry.Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Find(id, teamSpaceId));

    public ValueTask SaveAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Save(proposal);
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        Forget(id, teamSpaceId);
        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<Foundry.Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AllIn(teamSpaceId));

    public ValueTask CommitAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken) => SaveAsync(proposal, cancellationToken);

    private static Foundry.Domain.Proposal.Proposal Copy(Foundry.Domain.Proposal.Proposal proposal)
    {
        var recall = new ProposalRecall();
        proposal.RecordTo(recall);
        return recall.Proposal();
    }
}
