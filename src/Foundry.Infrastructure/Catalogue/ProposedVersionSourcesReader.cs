using Foundry.Application.Design.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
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

    // A forge that does not answer is refused by the other context as RepositoryUnavailableException: the adapter translates
    // it into the catalogue's own CatalogueRepositoryUnavailableException.

    public async ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        try
        {
            return await pullRequests.OpenOnAsync(repository, cancellationToken);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    public async ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken)
    {
        try
        {
            return await pullRequests.ContractsOfAsync(repository, pullRequest, cancellationToken);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    public async ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken)
    {
        try
        {
            return await pullRequests.OutcomeOfAsync(repository, number, cancellationToken);
        }
        catch (RepositoryUnavailableException unavailable)
        {
            throw new CatalogueRepositoryUnavailableException(unavailable);
        }
    }

    public ValueTask<ProposedVersionIdentity?> IdentifyAsync(string content, CancellationToken cancellationToken) =>
        ValueTask.FromResult(versions.Identify(content));

    public ValueTask<IReadOnlyList<string>> GrpcServicesAsync(IReadOnlyList<PullRequestContract> files, CancellationToken cancellationToken) =>
        ValueTask.FromResult(versions.GrpcServices(files));

    public ValueTask<string?> GrpcProposalAsync(ProposedGrpcFiles proposed, CancellationToken cancellationToken) =>
        ValueTask.FromResult(versions.GrpcProposal(proposed));

    public ValueTask<ContractDocument> InForceAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        imported.InForceAsync(api, cancellationToken);

    public ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken) =>
        compatibility.ClassifyAsync(current, proposed, cancellationToken);

    public ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken) =>
        audits.AuditOfAsync(api, owner, auditedPrint, cancellationToken);

    public ValueTask<CountedDivergences> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        divergences.ReadUntilAsync(pass, cancellationToken);
}
