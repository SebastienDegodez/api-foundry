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
    public AuditsKept Kept(TeamSpaceId teamSpaceId) => audits.Kept(teamSpaceId);

    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        audits.KeptAsync(teamSpaceId, cancellationToken);

    public IReadOnlyList<OwnedApi> ImportedApis() => ownership.Imported();

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedApisAsync(CancellationToken cancellationToken) => ownership.ImportedAsync(cancellationToken);

    public RepositoryName? DeclaredRepository(TeamSpaceId teamSpaceId) => declared.DeclaredBy(teamSpaceId);

    public ApiOwner OwnerOfRepository(RepositoryName repository) => ownership.OfRepository(repository);

    public ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ownership.OfRepositoryAsync(repository, cancellationToken);

    public PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId) => primary.Of(teamSpaceId);
}
