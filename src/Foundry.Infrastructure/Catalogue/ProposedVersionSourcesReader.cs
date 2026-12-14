using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.ContractAudits;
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
    IContractCompatibility compatibility,
    ICatalogueAudits audits,
    ITrafficDivergencesGateway divergences) : IProposedVersionSources
{
    // The reads answer in the thread of the caller: the read underneath is that of a synchronous published or downstream
    // port, which the adapter never awaits (an adapter never blocks on a task).

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        pullRequests.OpenOnAsync(repository, cancellationToken);

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        pullRequests.ContractsOfAsync(repository, pullRequest, cancellationToken);

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        pullRequests.OutcomeOfAsync(repository, number, cancellationToken);

    public ValueTask<ProposedVersionIdentity?> IdentifyAsync(string content, CancellationToken cancellationToken) =>
        ValueTask.FromResult(versions.Identify(content));

    public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        imported.InForceAsync(api, cancellationToken);

    public ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        compatibility.ClassifyAsync(current, proposed, cancellationToken);

    public ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken) =>
        audits.AuditOfAsync(api, owner, auditedPrint, cancellationToken);

    public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        divergences.CountedUntilAsync(pass, cancellationToken);
}
