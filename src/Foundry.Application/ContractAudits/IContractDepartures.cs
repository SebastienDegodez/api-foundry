using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: what the contract of one API departs from in the traffic the team space sees (E2.10, E2.13). Contract governance
/// reads no traffic itself: the composition root answers it through Test design's published query
/// <c>IDesignContractDepartures</c>, whose answer the adapter translates into <see cref="ContractDepartures"/>. An API the
/// team space sees no divergence of is refused with <see cref="ContractDeparturesNotFoundException"/> (§11 Isolation).
/// </summary>
public interface IContractDepartures
{
    /// <summary>The departures of that API, or <see cref="ContractDeparturesNotFoundException"/> when the team space sees none.</summary>
    ValueTask<ContractDepartures> OfAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken);
}
