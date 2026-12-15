namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (E2.10, E2.13): what the contract of one API departs from in the traffic the team
/// space sees, as Contract governance updates it. Implemented by <see cref="ContractDeparturesOfDesign"/>; an API the team
/// space sees no divergence of is <see cref="DivergenceNotFoundException"/> (§11 Isolation). Reads only.
/// </summary>
public interface IDesignContractDepartures
{
    /// <summary>The departures of that API, or <see cref="DivergenceNotFoundException"/> when the team space sees none.</summary>
    ValueTask<PublishedContractDepartures> RetrieveAsync(RetrieveContractDeparturesQuery query, CancellationToken cancellationToken);
}
