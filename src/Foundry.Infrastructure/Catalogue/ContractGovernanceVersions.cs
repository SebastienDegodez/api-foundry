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

    public IReadOnlyList<string> GrpcServices(IReadOnlyList<PullRequestContract> files) => versions.GrpcServices(Translated(files));

    public string? GrpcProposal(ProposedGrpcFiles proposed) => versions.GrpcProposal(new GrpcContractChange(proposed.InForce, proposed.Service, Translated(proposed.Files)));

    private static IReadOnlyList<GrpcContractFile> Translated(IReadOnlyList<PullRequestContract> files) => [.. files.Select(file => new GrpcContractFile(file.Path, file.Content))];

    private static ProposedVersionIdentity Identified(IdentifiedContract identified) => new(
        identified.Name,
        identified.Version,
        identified.Print,
        [.. identified.Operations.Select(operation => new ProposedVersionOperation(operation.Key, operation.Id))])
    {
        OfEvents = identified.OfEvents,
        OfGraphQl = identified.OfGraphQl,
        OfGrpc = identified.OfGrpc,
    };
}
