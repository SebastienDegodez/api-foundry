using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.ContractAudits.ContractSourceListViewModel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Lists the primary and secondary source of each contract of a team space, the secondary compared with its primary
/// (E2.4): the live contracts of the team space (<c>ListTeamContracts</c>) it owns or shares (§11 Isolation, API ownership
/// rule), paired by the name and version of their API, the copy in the source the team designates primary
/// (<c>RetrievePrimarySource</c>) being primary when both sources hold that version, every version its own row, the other
/// secondary and compared with it by <c>diff.classifier v1</c>. A contract Foundry cannot outline is left out. Reads only:
/// nothing is written anywhere, the secondary is never changed.
/// </summary>
public sealed class ListContractSourcesUseCase(
    ListTeamContractsUseCase contracts,
    IContractOutlines outlines,
    RetrievePrimarySourceUseCase primary,
    ClassifyCompatibilityUseCase classify)
{
    public ContractSourceListViewModel List(TeamSpaceId teamSpaceId)
    {
        var listed = contracts.List(teamSpaceId);
        var designated = primary.Retrieve(teamSpaceId).Identifier;
        var byApi = new OrderedDictionary<ApiIdentity, List<Copy>>();
        foreach (var copy in listed.Contracts.Where(contract => contract.Owner.Admits(teamSpaceId)).Select(Outlined).OfType<Copy>())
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

    private Copy? Outlined(TeamContract contract)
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
        var compatibility = classify.Classify(primaryCopy.Contract.Content, secondary.Contract.Content);
        var operations = compatibility.Changes.Select(change => change.Operation).Distinct().LongCount();
        var comparison = compatibility.Compatibility == ContractCompatibilityViewModel.Unavailable
            ? NotCompared
            : operations == 0 ? InSync : Differs;
        return new ContractSourcesView(
            primaryCopy.Api.Name.Value, primaryCopy.Api.Version.Value, primaryCopy.View(), secondary.View(), comparison, (int)operations);
    }

    /// <summary>One copy of a contract and the API its outline names.</summary>
    private sealed record Copy(TeamContract Contract, ApiIdentity Api)
    {
        internal SourceView View() => new(Contract.Source, Contract.Artifact, Contract.Source + ":" + Contract.Artifact);
    }
}
