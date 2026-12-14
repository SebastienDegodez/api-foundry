namespace Foundry.Application.Shared.Design;

/// <summary>
/// Test design's open host service (E2.10, E2.13): what the contract of one API departs from in the traffic the team space
/// sees, as Contract governance updates it. Implemented by Test design's <c>RetrieveContractDeparturesUseCase</c>; an API
/// the team space sees no divergence of is <see cref="DivergenceNotFoundException"/> (§11 Isolation). Reads only.
/// </summary>
public interface IContractDepartures
{
    /// <summary>The departures of that API, or <see cref="DivergenceNotFoundException"/> when the team space sees none.</summary>
    ValueTask<ContractDeparturesViewModel> RetrieveAsync(RetrieveContractDeparturesQuery query, CancellationToken cancellationToken);
}
