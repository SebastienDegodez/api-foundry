using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IContractVersions"/> (FR-301): asks Contract governance's published <see cref="IContractIdentities"/>
/// and translates the answer into the catalogue's own record, field by field. The composition of the two contexts lives
/// here, never in a use case.
/// </summary>
internal sealed class ContractGovernanceVersions(IContractIdentities versions) : IContractVersions
{
    public ProposedVersionIdentity? Identify(string content) =>
        versions.Identify(content) is { } identified ? Identified(identified) : null;

    private static ProposedVersionIdentity Identified(IdentifiedContract identified) => new(
        identified.Name,
        identified.Version,
        identified.Print,
        [.. identified.Operations.Select(operation => new ProposedVersionOperation(operation.Key, operation.Id))])
    {
        OfEvents = identified.OfEvents,
        OfGraphQl = identified.OfGraphQl,
    };
}
