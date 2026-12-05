using Foundry.Application.Languages;
using Foundry.Domain.Languages;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Languages;

/// <summary>Double of the proposals of the team spaces, in memory.</summary>
internal sealed class InMemoryProposals : IProposals
{
    private readonly Dictionary<(ProposalId, TeamSpaceId), Proposal> proposals = [];

    public Proposal? Find(ProposalId proposalId, TeamSpaceId teamSpaceId) =>
        proposals.GetValueOrDefault((proposalId, teamSpaceId));

    public void Save(ProposalId proposalId, TeamSpaceId teamSpaceId, Proposal proposal) =>
        proposals[(proposalId, teamSpaceId)] = proposal;
}
