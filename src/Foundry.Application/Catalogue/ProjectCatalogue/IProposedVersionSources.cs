using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301, NFR-03): the reads a pass makes, each one as it is asked. The
/// pull requests open on a bound repository and their contract files (<see cref="IRepositoryPullRequestsGateway"/>), the outcome of
/// one no longer open, the identity of a contract text (<see cref="IContractVersions"/>), the contract Microcks holds of
/// the version in force (<see cref="IImportedContracts"/>) and its classification by <c>diff.classifier v1</c>
/// (<see cref="IContractCompatibility"/>). The adapter only reads and forwards; the decisions are
/// <see cref="ProposedVersionPass"/>'s. It also carries the two other reads of a pass over the REST entries, the audit of a
/// contract (<see cref="ICatalogueAudits"/>) and the divergences counted in the window of traffic that ends at the pass
/// (<see cref="ITrafficDivergencesGateway"/>), decided by <c>RestApiIndicators</c>. Owned by the catalogue.
/// </summary>
public interface IProposedVersionSources
{
    ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken);

    ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken);

    ValueTask<ProposedVersionIdentity?> IdentifyAsync(string content, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<string>> GrpcServicesAsync(IReadOnlyList<PullRequestContract> files, CancellationToken cancellationToken);

    ValueTask<string?> GrpcProposalAsync(ProposedGrpcFiles proposed, CancellationToken cancellationToken);

    ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken);

    ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken);

    ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken);

    ValueTask<CountedDivergences> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken);
}
