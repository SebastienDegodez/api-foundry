using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The contract audit's port <see cref="IAuditContractsSources"/>: forwards each read to the port that answers it, the owned
/// audits' reads to <see cref="IOwnedAuditSources"/>. Owns no rule.
/// </summary>
internal sealed class AuditContractSourceReader(
    IOwnedAuditSources owned,
    ITeamContracts teamContracts,
    IContractOutlines outlines,
    IAuditRuleChoices choices) : IAuditContractsSources
{
    public ValueTask<AuditableContracts> ContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        teamContracts.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<TeamAuditChoices> RuleChoicesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        choices.OfAsync(teamSpaceId, cancellationToken);

    public ContractOutline Outline(string content) => outlines.Outline(content);

    public ValueTask<AuditsKept> KeptAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        owned.KeptAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<ImportedApiOwner>> ImportedApisAsync(CancellationToken cancellationToken) => owned.ImportedApisAsync(cancellationToken);

    public ValueTask<RepositoryName?> DeclaredRepositoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        owned.DeclaredRepositoryAsync(teamSpaceId, cancellationToken);

    public ValueTask<ApiOwner> OwnerOfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owned.OwnerOfRepositoryAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owned.AssignedAsync(cancellationToken);

    public ValueTask<PrimarySource> PrimarySourceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        owned.PrimarySourceOfAsync(teamSpaceId, cancellationToken);
}
