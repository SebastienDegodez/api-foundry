using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.NominalExamples;

/// <summary>
/// In-memory proposal store of the acceptance tests (internal gateway, in-memory by policy). It is also the unit of work
/// the Java scenarios gave the submission as <c>proposals::save</c>. Port of InMemoryProposalRepository.java.
/// </summary>
internal sealed class InMemoryProposalRepository : IProposalRepository, IUnitOfWork
{
    private readonly List<Foundry.Domain.Proposal.Proposal> proposals = [];

    public Foundry.Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) =>
        proposals.FirstOrDefault(proposal => proposal.IsIdentifiedBy(id, teamSpaceId));

    public void Save(Foundry.Domain.Proposal.Proposal proposal)
    {
        proposals.RemoveAll(stored => stored.SharesIdentityWith(proposal));
        proposals.Add(proposal);
    }

    public IReadOnlyList<Foundry.Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) =>
        [.. proposals.Where(proposal => proposal.BelongsTo(teamSpaceId))];

    public void Commit(Foundry.Domain.Proposal.Proposal proposal) => Save(proposal);
}
