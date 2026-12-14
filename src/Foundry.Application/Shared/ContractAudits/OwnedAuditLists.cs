using Foundry.Application.Shared.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// The audits a team space may see (API ownership rule, §11 Isolation), read through <see cref="IOwnedAuditSources"/> in the
/// order the audits have always read them. <see cref="AuditVisibility"/> decides; this pure static holds the reads, the
/// tolerance of a Microcks that does not answer and the refusals as not found. Shared by the audit use cases.
/// </summary>
internal static class OwnedAuditLists
{
    /// <summary>The audits the team space sees, the common APIs among them and the sources not reached.</summary>
    public static AuditOverviewViewModel Overview(
        IOwnedAuditSources sources,
        TeamSpaceId teamSpaceId,
        IReadOnlyList<string> unreached,
        IReadOnlyList<string> unreadable)
    {
        var visibility = new AuditVisibility(teamSpaceId);
        var owners = Owners(sources);
        return AuditOverviewViewModel.Of(
            Shown(sources, teamSpaceId, visibility, owners),
            unreached,
            unreadable,
            owners is null ? new HashSet<ApiIdentity>() : Common(owners),
            sources.PrimarySourceOf(teamSpaceId));
    }

    /// <summary>The audit of this contract; refused as not found when the team space may not see it.</summary>
    public static ContractAudited One(IOwnedAuditSources sources, TeamSpaceId teamSpaceId, string contract) =>
        OneWith(sources, new AuditVisibility(teamSpaceId), teamSpaceId, contract);

    /// <summary>The audit of this contract when it is the primary copy; refused when it is the secondary one.</summary>
    public static ContractAudited Primary(IOwnedAuditSources sources, TeamSpaceId teamSpaceId, string contract)
    {
        var visibility = new AuditVisibility(teamSpaceId);
        var audited = OneWith(sources, visibility, teamSpaceId, contract);
        var shown = Shown(sources, teamSpaceId, visibility, Owners(sources));
        return SourceRoles.Of(shown, sources.PrimarySourceOf(teamSpaceId)).Of(audited) == SourceRoles.Secondary
            ? throw new ContractIsSecondarySourceException(contract, SourceRoles.PrimaryKeyOf(audited, shown))
            : audited;
    }

    private static ContractAudited OneWith(
        IOwnedAuditSources sources,
        AuditVisibility visibility,
        TeamSpaceId teamSpaceId,
        string contract)
    {
        var kept = sources.Kept(teamSpaceId);
        var audited = kept.Audits.FirstOrDefault(audit => audit.Key() == contract) ?? throw new ContractAuditNotFoundException(contract);
        var admitted = AuditVisibility.Admits(
            audited,
            AuditVisibility.ReadsRepository(audited) && RepositoryAdmits(sources, visibility, teamSpaceId, kept),
            AuditVisibility.ReadsOwner(audited) && OwnerAdmits(sources, visibility, audited));
        return admitted ? audited : throw new ContractAuditNotFoundException(contract);
    }

    private static List<ContractAudited> Shown(
        IOwnedAuditSources sources,
        TeamSpaceId teamSpaceId,
        AuditVisibility visibility,
        Dictionary<ApiIdentity, ApiOwner>? owners)
    {
        var snapshot = sources.Kept(teamSpaceId);
        var repository = RepositoryAdmits(sources, visibility, teamSpaceId, snapshot);
        return visibility.Shown(snapshot.Audits, repository, owners);
    }

    private static bool RepositoryAdmits(
        IOwnedAuditSources sources,
        AuditVisibility visibility,
        TeamSpaceId teamSpaceId,
        AuditsKept kept) =>
        kept.ReadFrom is { } read
        && AuditVisibility.Declares(sources.DeclaredRepository(teamSpaceId), read)
        && visibility.OwnerAdmits(sources.OwnerOfRepository(read));

    private static bool OwnerAdmits(IOwnedAuditSources sources, AuditVisibility visibility, ContractAudited audited) =>
        visibility.OwnerAdmits(OwnerOf(sources, audited));

    private static ApiOwner OwnerOf(IOwnedAuditSources sources, ContractAudited audited)
    {
        try
        {
            return OwnedApi.OfImported(sources.ImportedApis(), audited.Audit.Contract.Api);
        }
        catch (ImportedApiNotFoundException)
        {
            throw new ContractAuditNotFoundException(audited.Key());
        }
    }

    private static HashSet<ApiIdentity> Common(Dictionary<ApiIdentity, ApiOwner> owners) =>
        [.. owners.Where(owner => owner.Value.IsCommon()).Select(owner => owner.Key)];

    /// <summary>The owner of each imported API; none when Microcks does not answer.</summary>
    private static Dictionary<ApiIdentity, ApiOwner>? Owners(IOwnedAuditSources sources)
    {
        try
        {
            var owners = new Dictionary<ApiIdentity, ApiOwner>();
            sources.ImportedApis().ToList().ForEach(owned => owners.TryAdd(owned.Api, owned.Owner));
            return owners;
        }
        catch (MicrocksUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
