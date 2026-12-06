using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// In-memory proposal store of the acceptance tests (internal gateway, in-memory by policy). It is also the unit of work
/// the Java scenarios gave the submission as <c>proposals::save</c>. As the file store, it keeps what a proposal records
/// (<see cref="ProposalRecall"/>), never the object itself: a change a use case does not commit is lost, and a scenario
/// reads only what was saved. Port of InMemoryProposalRepository.java.
/// </summary>
internal sealed class InMemoryProposalRepository : IProposalRepository, IUnitOfWork
{
    private readonly List<Foundry.Domain.Proposal.Proposal> proposals = [];
    private readonly Func<Foundry.Domain.Proposal.Proposal, Foundry.Domain.Proposal.Proposal> kept;

    public InMemoryProposalRepository()
        : this(Copy)
    {
    }

    private InMemoryProposalRepository(Func<Foundry.Domain.Proposal.Proposal, Foundry.Domain.Proposal.Proposal> kept) =>
        this.kept = kept;

    /// <summary>
    /// A store that keeps the proposal objects themselves, as <c>InMemoryProposalStore</c> does: a change is seen even
    /// uncommitted. Only for automatic-acceptance.feature S18, whose acceptance kept before the journal fails is never
    /// committed by <c>AcceptAutomaticallyUseCase</c>.
    /// </summary>
    public static InMemoryProposalRepository KeepingObjects() => new(proposal => proposal);

    public Foundry.Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) =>
        proposals.Where(proposal => proposal.IsIdentifiedBy(id, teamSpaceId)).Select(kept).FirstOrDefault();

    public void Save(Foundry.Domain.Proposal.Proposal proposal)
    {
        proposals.RemoveAll(stored => stored.SharesIdentityWith(proposal));
        proposals.Add(kept(proposal));
    }

    public IReadOnlyList<Foundry.Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) =>
        [.. proposals.Where(proposal => proposal.BelongsTo(teamSpaceId)).Select(kept)];

    public void Commit(Foundry.Domain.Proposal.Proposal proposal) => Save(proposal);

    private static Foundry.Domain.Proposal.Proposal Copy(Foundry.Domain.Proposal.Proposal proposal)
    {
        var recall = new ProposalRecall();
        proposal.RecordTo(recall);
        return recall.Proposal();
    }
}
