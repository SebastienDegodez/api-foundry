using Foundry.Application.Shared;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.ContractAudits.ContractSourceListViewModel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Lists the primary and secondary source of each contract of a team space, the secondary compared with its primary
/// (E2.4): the live contracts of the team space (<c>ITeamContracts</c>) it owns or shares (§11 Isolation, API ownership
/// rule), paired by the name and version of their API, the copy in the source the team designates primary
/// (<c>ITeamSpacePrimarySources</c>) being primary when both sources hold that version, every version its own row, the other
/// secondary and compared with it by <c>diff.classifier v1</c>. A contract Foundry cannot outline is left out. Reads only:
/// nothing is written anywhere, the secondary is never changed.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListContractSourcesUseCase(
    ITeamContracts contracts,
    IContractOutlines outlines,
    IPrimarySources primary,
    IContractShapes shapes,
    IUserAuthorization user)
{
    public async Task<ContractSourceListViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        var listed = await contracts.OfAsync(teamSpaceId, cancellationToken);
        var designated = (await primary.OfAsync(teamSpaceId, cancellationToken)).Identifier;
        var byApi = new OrderedDictionary<ApiIdentity, List<Copy>>();
        foreach (var copy in listed.AdmittedTo(teamSpaceId).Select(Outlined).OfType<Copy>().Where(copy => listed.Assigned.LeaveTo(teamSpaceId, copy.Api.Name)))
        {
            Add(byApi, copy);
        }
        return new ContractSourceListViewModel(
            [.. byApi.Values.SelectMany(copies => Rows(copies, designated))], [.. listed.Unreached]);
    }

    private static void Add(OrderedDictionary<ApiIdentity, List<Copy>> byApi, Copy copy)
    {
        if (!byApi.TryGetValue(copy.Api, out var copies))
        {
            byApi.Add(copy.Api, copies = []);
        }
        copies.Add(copy);
    }

    private Copy? Outlined(AuditableContract contract)
    {
        try
        {
            return new Copy(contract, outlines.Outline(contract.Content).Api);
        }
        catch (Exception notOutlined) when (notOutlined is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    /// <summary>
    /// The rows of one API name and version: the first copy in the designated source primary, compared with each copy of
    /// the other source, every one of them secondary as the audit holds it (two copies of the repository with Microcks
    /// primary are both secondary, never one shown correctable that the audit refuses), when both sources hold that
    /// version; every other copy a row of its own, never dropped.
    /// </summary>
    private IEnumerable<ContractSourcesView> Rows(List<Copy> copies, string designated)
    {
        var primaryCopy = copies.FirstOrDefault(copy => copy.Contract.Source == designated);
        IReadOnlyList<Copy> secondaries = primaryCopy is null ? [] : [.. copies.Where(copy => copy.Contract.Source != designated)];
        var pairs = secondaries.Select(other => Compared(primaryCopy!, other));
        var alone = copies
            .Where(copy => secondaries.Count == 0 || (!ReferenceEquals(copy, primaryCopy) && !secondaries.Contains(copy)))
            .Select(Unpaired);
        return [.. pairs.Concat(alone)];
    }

    private static ContractSourcesView Unpaired(Copy copy) =>
        new(copy.Api.Name.Value, copy.Api.Version.Value, copy.View(), null, NotCompared, 0);

    private ContractSourcesView Compared(Copy primaryCopy, Copy secondary)
    {
        var report = ContractCompatibilityViews.Report(shapes, primaryCopy.Contract.Content, secondary.Contract.Content);
        if (report is null)
        {
            return new ContractSourcesView(
                primaryCopy.Api.Name.Value, primaryCopy.Api.Version.Value, primaryCopy.View(), secondary.View(), NotCompared, 0);
        }
        var operations = report.Changes.Values.Select(change => change.Change.Fact.Place.Operation).Distinct().LongCount();
        return new ContractSourcesView(
            primaryCopy.Api.Name.Value, primaryCopy.Api.Version.Value, primaryCopy.View(), secondary.View(),
            operations == 0 ? InSync : Differs, (int)operations);
    }

    /// <summary>One copy of a contract and the API its outline names.</summary>
    private sealed record Copy(AuditableContract Contract, ApiIdentity Api)
    {
        internal SourceView View() => new(Contract.Source, Contract.Artifact, Contract.Source + ":" + Contract.Artifact);
    }
}
