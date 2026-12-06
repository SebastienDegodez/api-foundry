using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// The previews kept within a scenario, by team space and digest: none expires within it.
/// </summary>
internal sealed class KeptPreviews : IPreviewedTrafficContractsGateway
{
    private readonly Dictionary<(TeamSpaceId, string), ConsolidatedContractViewModel> kept = [];

    public void Keep(TeamSpaceId teamSpaceId, string digest, ConsolidatedContractViewModel contract) => kept[(teamSpaceId, digest)] = contract;

    public ConsolidatedContractViewModel? Previewed(TeamSpaceId teamSpaceId, string digest) => kept.GetValueOrDefault((teamSpaceId, digest));
}
