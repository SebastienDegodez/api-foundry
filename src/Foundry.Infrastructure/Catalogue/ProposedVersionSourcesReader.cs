using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IProposedVersionSources"/> (FR-301, NFR-03): reads and forwards each read of a pass to the port it
/// names, and decides nothing.
/// </summary>
internal sealed class ProposedVersionSourcesReader(
    IRepositoryPullRequestsGateway pullRequests,
    IContractVersions versions,
    IImportedContracts imported,
    IContractCompatibility compatibility) : IProposedVersionSources
{
    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => pullRequests.OpenOn(repository);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        pullRequests.ContractsOf(repository, pullRequest);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => pullRequests.OutcomeOf(repository, number);

    public IdentifiedContract? Identify(string content) => versions.Identify(content);

    public ContractDocument InForce(ApiIdentity api) => imported.InForce(api);

    public ContractCompatibilityViewModel Classify(string current, string proposed) => compatibility.Classify(current, proposed);
}
