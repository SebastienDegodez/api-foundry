using Foundry.Application.Catalogue;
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

    public ProposedVersionIdentity? Identify(string content) => versions.Identify(content);

    public ContractDocument InForce(ApiIdentity api) => imported.InForce(api);

    public CatalogueCompatibility Classify(string current, string proposed) => compatibility.Classify(current, proposed);

    // The twins answer what the sync members answer, in the thread of the caller: the read underneath is still that of its
    // sync port, which the adapter never awaits (an adapter never blocks on a task).

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult(OpenOn(repository));

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ContractsOf(repository, pullRequest));

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        ValueTask.FromResult(OutcomeOf(repository, number));

    public ValueTask<ProposedVersionIdentity?> IdentifyAsync(string content, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Identify(content));

    public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult(InForce(api));

    public ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Classify(current, proposed));
}
