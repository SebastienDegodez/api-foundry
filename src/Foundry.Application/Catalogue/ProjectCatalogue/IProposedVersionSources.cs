using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301, NFR-03): the reads a pass makes, each one as it is asked. The
/// pull requests open on a bound repository and their contract files (<see cref="IRepositoryPullRequestsGateway"/>), the outcome of
/// one no longer open, the identity of a contract text (<see cref="IContractVersions"/>), the contract Microcks holds of
/// the version in force (<see cref="IImportedContracts"/>) and its classification by <c>diff.classifier v1</c>
/// (<see cref="IContractCompatibility"/>). Synchronous while its callers are: an adapter never blocks on a task. The
/// adapter only reads and forwards; the decisions are <see cref="ProposedVersionPass"/>'s. Owned by the catalogue.
/// </summary>
public interface IProposedVersionSources
{
    IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository);

    IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest);

    PullRequestOutcome? OutcomeOf(RepositoryName repository, int number);

    ProposedVersionIdentity? Identify(string content);

    ContractDocument InForce(ApiIdentity api);

    CatalogueCompatibility Classify(string current, string proposed);

    /// <summary>The async twin of <see cref="OpenOn"/>.</summary>
    ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ContractsOf"/>.</summary>
    ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="OutcomeOf"/>.</summary>
    ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Identify"/>.</summary>
    ValueTask<ProposedVersionIdentity?> IdentifyAsync(string content, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="InForce"/>.</summary>
    ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Classify"/>.</summary>
    ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken);
}
