using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The audits a team space may see (API ownership rule, §11 Isolation), read through <see cref="OwnedAuditReads"/> in the
/// order the audits have always read them. <see cref="AuditVisibility"/> decides; this pure static holds the reads, the
/// tolerance of a Microcks that does not answer and the refusals as not found. Shared by the audit use cases.
/// </summary>
internal static class OwnedAuditLists
{
    /// <summary>The audits the team space sees, never that of an API no team owns (A4.2), and the sources not reached.</summary>
    public static async ValueTask<AuditOverviewViewModel> OverviewAsync(
        OwnedAuditReads sources,
        TeamSpaceId teamSpaceId,
        IReadOnlyList<string> unreached,
        IReadOnlyList<string> unreadable,
        CancellationToken cancellationToken)
    {
        return AuditOverviewViewModel.Of(
            await SeenByAsync(sources, teamSpaceId, cancellationToken),
            unreached,
            unreadable,
            await sources.PrimarySourceOfAsync(teamSpaceId, cancellationToken));
    }

    /// <summary>The audits themselves the team space sees.</summary>
    public static async ValueTask<List<ContractAudited>> SeenByAsync(OwnedAuditReads sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await ShownAsync(sources, teamSpaceId, new AuditVisibility(teamSpaceId), await OwnersAsync(sources, cancellationToken), cancellationToken);

    /// <summary>The audit of this contract; refused as not found when the team space may not see it.</summary>
    public static ValueTask<ContractAudited> OneAsync(
        OwnedAuditReads sources, TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken) =>
        OneWithAsync(sources, new AuditVisibility(teamSpaceId), teamSpaceId, contract, cancellationToken);

    /// <summary>The audit of this contract when it is the primary copy; refused when it is the secondary one.</summary>
    public static async ValueTask<ContractAudited> PrimaryAsync(
        OwnedAuditReads sources, TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken)
    {
        var visibility = new AuditVisibility(teamSpaceId);
        var audited = await OneWithAsync(sources, visibility, teamSpaceId, contract, cancellationToken);
        var shown = await SeenByAsync(sources, teamSpaceId, cancellationToken);
        return SourceRoles.Of(shown, await sources.PrimarySourceOfAsync(teamSpaceId, cancellationToken)).Of(audited) == SourceRoles.Secondary
            ? throw new ContractIsSecondarySourceException(contract, SourceRoles.PrimaryKeyOf(audited, shown))
            : audited;
    }

    private static async ValueTask<ContractAudited> OneWithAsync(
        OwnedAuditReads sources,
        AuditVisibility visibility,
        TeamSpaceId teamSpaceId,
        string contract,
        CancellationToken cancellationToken)
    {
        var kept = await KeptAsync(sources, teamSpaceId, cancellationToken);
        var audited = kept.Audits.FirstOrDefault(audit => audit.Key() == contract) ?? throw new ContractAuditNotFoundException(contract);
        var admitted = AuditVisibility.Admits(
            audited,
            AuditVisibility.ReadsRepository(audited) && await RepositoryAdmitsAsync(sources, visibility, teamSpaceId, kept, cancellationToken),
            AuditVisibility.ReadsOwner(audited) && await OwnerAdmitsAsync(sources, visibility, audited, cancellationToken));
        return admitted ? audited : throw new ContractAuditNotFoundException(contract);
    }

    private static async ValueTask<List<ContractAudited>> ShownAsync(
        OwnedAuditReads sources,
        TeamSpaceId teamSpaceId,
        AuditVisibility visibility,
        Dictionary<ApiIdentity, ApiOwner>? owners,
        CancellationToken cancellationToken)
    {
        var snapshot = await KeptAsync(sources, teamSpaceId, cancellationToken);
        var repository = await RepositoryAdmitsAsync(sources, visibility, teamSpaceId, snapshot, cancellationToken);
        return visibility.Shown(snapshot.Audits, repository, owners);
    }

    /// <summary>
    /// The audits kept for the team space but those of an API an administrator assigned to another one since (A4.1): neither the
    /// repository of a git audit nor a Microcks that does not answer would tell it.
    /// </summary>
    private static async ValueTask<AuditsKept> KeptAsync(OwnedAuditReads sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var assigned = await sources.AssignedAsync(cancellationToken);
        var kept = await sources.KeptAsync(teamSpaceId, cancellationToken);
        return kept with { Audits = [.. kept.Audits.Where(audit => assigned.LeaveTo(teamSpaceId, audit.Audit.Contract.Api.Name))] };
    }

    private static async ValueTask<bool> RepositoryAdmitsAsync(
        OwnedAuditReads sources,
        AuditVisibility visibility,
        TeamSpaceId teamSpaceId,
        AuditsKept kept,
        CancellationToken cancellationToken) =>
        kept.ReadFrom is { } read
        && AuditVisibility.Declares(await sources.DeclaredRepositoryAsync(teamSpaceId, cancellationToken), read)
        && visibility.OwnerAdmits(await sources.OwnerOfRepositoryAsync(read, cancellationToken));

    private static async ValueTask<bool> OwnerAdmitsAsync(
        OwnedAuditReads sources, AuditVisibility visibility, ContractAudited audited, CancellationToken cancellationToken) =>
        visibility.OwnerAdmits(await OwnerOfAsync(sources, audited, cancellationToken));

    /// <summary>The owner of the API of this audit; refused with <see cref="ApiWithoutOwnerException"/> when no team owns it any more (A4.2).</summary>
    private static async ValueTask<ApiOwner> OwnerOfAsync(OwnedAuditReads sources, ContractAudited audited, CancellationToken cancellationToken)
    {
        var api = audited.Audit.Contract.Api;
        var owner = (await sources.ImportedApisAsync(cancellationToken)).FirstOrDefault(owned => owned.Api == api)?.Owner ?? throw new ContractAuditNotFoundException(audited.Key());
        owner.RequireOneOf(api.Name);
        return owner;
    }

    /// <summary>The owner of each imported API; none when Microcks does not answer.</summary>
    private static async ValueTask<Dictionary<ApiIdentity, ApiOwner>?> OwnersAsync(OwnedAuditReads sources, CancellationToken cancellationToken)
    {
        try
        {
            var owners = new Dictionary<ApiIdentity, ApiOwner>();
            (await sources.ImportedApisAsync(cancellationToken)).ToList().ForEach(owned => owners.TryAdd(owned.Api, owned.Owner));
            return owners;
        }
        catch (ImportedContractsUnavailableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
