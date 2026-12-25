using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The owned audits' port <see cref="IOwnedAuditSources"/>: forwards each read to the port that answers it. Owns no rule.
/// </summary>
internal sealed class OwnedAuditSourceReader(
    IContractAuditsGateway audits,
    IDesignContractOwners ownership,
    IDeclaredRepositories declared,
    IPrimarySources primary) : IOwnedAuditSources
{
    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        audits.KeptAsync(teamSpaceId, cancellationToken);

    public async ValueTask<IReadOnlyList<ImportedApiOwner>> ImportedApisAsync(CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await ownership.ImportedAsync(cancellationToken)).Select(api => new ImportedApiOwner(api.Api, api.Owner))];
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new ImportedContractsUnavailableException(unavailable);
        }
    }

    public ValueTask<RepositoryName?> DeclaredRepositoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        declared.DeclaredByAsync(teamSpaceId, cancellationToken);

    public ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ownership.OfRepositoryAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => ownership.AssignedAsync(cancellationToken);

    public ValueTask<PrimarySource> PrimarySourceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        primary.OfAsync(teamSpaceId, cancellationToken);
}
