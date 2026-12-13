using Foundry.Application.Catalogue;
using Foundry.Application.Proposal.Published;

namespace Foundry.UnitTest.Catalogue;

/// <summary>No contract proposed from traffic in any team space: the catalogue of these scenarios lists the APIs of Microcks only.</summary>
internal sealed class NoProposedApis : IProposedApisGateway
{
    public static readonly NoProposedApis Instance = new();

    public IReadOnlyList<ProposedApiViewModel> Proposed() => [];
}
