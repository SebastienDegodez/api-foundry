using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The audits a team space may see (API ownership rule, §11 Isolation): its repository's, while the administrator still
/// binds that repository to it; those of the Microcks APIs it owns or that are common; never another team's.
/// </summary>
public sealed class OwnedAudits(
    IContractAuditsGateway audits,
    ApiOwnership ownership,
    RetrieveDeclaredContractFilesUseCase declared,
    RetrievePrimarySourceUseCase primarySource)
{
    public AuditOverviewViewModel Overview(TeamSpaceId teamSpaceId, IReadOnlyList<string> unreached, IReadOnlyList<string> unreadable)
    {
        var owners = Owners();
        return AuditOverviewViewModel.Of(
            Shown(teamSpaceId, owners),
            unreached,
            unreadable,
            owners is null ? new HashSet<ApiIdentity>() : Common(owners),
            primarySource.Retrieve(teamSpaceId));
    }

    /// <summary>The audit of this contract; refused as not found when the team space may not see it.</summary>
    public ContractAudited One(TeamSpaceId teamSpaceId, string contract)
    {
        var kept = audits.Kept(teamSpaceId);
        var audited = kept.Audits.FirstOrDefault(audit => audit.Key() == contract) ?? throw new ContractAuditNotFoundException(contract);
        var admitted = audited.Source() == SourceKind.Git ? RepositoryAdmits(teamSpaceId, kept) : IsOwned(audited, teamSpaceId);
        return admitted ? audited : throw new ContractAuditNotFoundException(contract);
    }

    /// <summary>The audit of this contract when it is the primary copy; refused when it is the secondary one.</summary>
    public ContractAudited Primary(TeamSpaceId teamSpaceId, string contract)
    {
        var audited = One(teamSpaceId, contract);
        var shown = Shown(teamSpaceId, Owners());
        return SourceRoles.Of(shown, primarySource.Retrieve(teamSpaceId)).Of(audited) == SourceRoles.Secondary
            ? throw new ContractIsSecondarySourceException(contract, SourceRoles.PrimaryKeyOf(audited, shown))
            : audited;
    }

    private List<ContractAudited> Shown(TeamSpaceId teamSpaceId, Dictionary<ApiIdentity, ApiOwner>? owners)
    {
        var snapshot = audits.Kept(teamSpaceId);
        var repository = RepositoryAdmits(teamSpaceId, snapshot);
        var kept = snapshot.Audits.Where(audited => audited.Source() != SourceKind.Git || repository);
        return [.. owners is null ? kept : kept.Where(audited => IsShown(audited, teamSpaceId, owners))];
    }

    private bool RepositoryAdmits(TeamSpaceId teamSpaceId, AuditsKept kept) =>
        kept.ReadFrom is { } read && declared.Retrieve(teamSpaceId)?.Repository == read && ownership.OfRepository(read).Admits(teamSpaceId);

    private bool IsOwned(ContractAudited audited, TeamSpaceId teamSpaceId) =>
        audited.Source() != SourceKind.Microcks || OwnerOf(audited).Admits(teamSpaceId);

    private ApiOwner OwnerOf(ContractAudited audited)
    {
        try
        {
            return ownership.OfImported(audited.Audit.Contract.Api);
        }
        catch (ImportedApiNotFoundException)
        {
            throw new ContractAuditNotFoundException(audited.Key());
        }
    }

    private static bool IsShown(ContractAudited audited, TeamSpaceId teamSpaceId, Dictionary<ApiIdentity, ApiOwner> owners) =>
        audited.Source() != SourceKind.Microcks
        || (owners.TryGetValue(audited.Audit.Contract.Api, out var owner) && owner.Admits(teamSpaceId));

    private static HashSet<ApiIdentity> Common(Dictionary<ApiIdentity, ApiOwner> owners) =>
        [.. owners.Where(owner => owner.Value.IsCommon()).Select(owner => owner.Key)];

    /// <summary>The owner of each imported API; none when Microcks does not answer.</summary>
    private Dictionary<ApiIdentity, ApiOwner>? Owners()
    {
        try
        {
            var owners = new Dictionary<ApiIdentity, ApiOwner>();
            ownership.Imported().ToList().ForEach(owned => owners.TryAdd(owned.Api, owned.Owner));
            return owners;
        }
        catch (MicrocksUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
