namespace Foundry.Application.Shared.Design;

/// <summary>
/// Test design's open host service (E2.10, E2.13): what the contract of one API departs from in the traffic the team space
/// sees, as Contract governance updates it. Implemented by Test design's <c>RetrieveContractDeparturesUseCase</c>; an API
/// the team space sees no divergence of is <see cref="DivergenceNotFoundException"/> (§11 Isolation). Reads only. The async twin is the
/// one an async caller awaits; the synchronous member stays for the callers that are synchronous.
/// </summary>
public interface IContractDepartures
{
    ContractDeparturesViewModel Retrieve(RetrieveContractDeparturesQuery query);

    /// <summary>The async twin of <see cref="Retrieve"/>: the same departures, the same refusals.</summary>
    ValueTask<ContractDeparturesViewModel> RetrieveAsync(RetrieveContractDeparturesQuery query, CancellationToken cancellationToken);
}
