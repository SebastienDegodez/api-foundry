using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The owned audits' port <see cref="IOwnedAuditSources"/>: forwards each read to the port that answers it. Owns no rule.
/// </summary>
internal sealed class OwnedAuditSourceReader(
    IContractAuditsGateway audits,
    IOwnedApis ownership,
    IDeclaredRepositories declared,
    IPrimarySources primary) : IOwnedAuditSources
{
    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        audits.KeptAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedApisAsync(CancellationToken cancellationToken) => ownership.ImportedAsync(cancellationToken);

    public RepositoryName? DeclaredRepository(TeamSpaceId teamSpaceId) => declared.DeclaredBy(teamSpaceId);

    public ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ownership.OfRepositoryAsync(repository, cancellationToken);

    public PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId) => primary.Of(teamSpaceId);
}
