using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The correspondences a team space binds its flows by (E2.4, §14): each contract it owns or shares (§11 Isolation, API
/// ownership rule), read through <c>ListTeamContracts</c>, an API in both sources being one API, with its name, its
/// Microcks label <see cref="Label"/> and the lines of its <c>.foundry/mappings.yaml</c> that name it by its name and
/// version. Another team's API is never a correspondence. A label or a mapping value longer than <see cref="Longest"/>
/// characters names nothing; while Microcks does not answer, no label binds. Reads only: the reads come through
/// <see cref="TrafficReads"/>, holds no port.
/// </summary>
internal static class TrafficFlows
{
    internal const string Label = "foundry-service-name";
    internal const int Longest = 255;
    private const string LabelPrefix = Label + "=";

    /// <summary>The table of these contracts, bound by the Microcks labels and the mapping lines read; pure.</summary>
    internal static CorrespondenceTable TableOf(
        TeamSpaceId teamSpaceId,
        TeamRestContracts.Read read,
        IReadOnlyDictionary<ApiIdentity, IReadOnlyList<string>> labels,
        IReadOnlyList<MappedFlows.MappedFlow> mapped) =>
        new(read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Select(contract => contract.Contract.Api)
            .Distinct()
            .Select(api => new ApiCorrespondences(api, Correspondences(api, labels, mapped)))
            .ToList());

    /// <summary>
    /// The lines of the team's <c>.foundry/mappings.yaml</c> that name an API the table does not hold (another team's, or
    /// none Foundry knows), by the key of their service: the API as the line writes it, <c>Shop API 1.0</c>. They bind
    /// nothing; the unmatched flow says so.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> UnknownApis(MappedFlows mapped, CorrespondenceTable table)
    {
        var known = table.Stream().Select(api => api.Api.Name.Value + " " + api.Api.Version.Value).ToHashSet(StringComparer.Ordinal);
        var unknown = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var flow in mapped.Flows
            .Where(flow => Names(flow.Service))
            .Where(flow => !known.Contains(Written(flow))))
        {
            unknown.TryAdd(new FlowName(flow.Service).Key, Written(flow));
        }
        return unknown;
    }

    private static string Written(MappedFlows.MappedFlow flow) =>
        flow.ApiName.Trim() + " " + flow.ApiVersion.Trim();

    private static Correspondences Correspondences(
        ApiIdentity api, IReadOnlyDictionary<ApiIdentity, IReadOnlyList<string>> labels, IReadOnlyList<MappedFlows.MappedFlow> mapped)
    {
        IEnumerable<Correspondence> byName = [Correspondence(BindingRule.ServiceName, api.Name.Value)];
        var byLabel = labels.GetValueOrDefault(api, [])
            .Where(label => label.StartsWith(LabelPrefix, StringComparison.Ordinal))
            .Select(label => label[LabelPrefix.Length..])
            .Where(Names)
            .Select(value => Correspondence(BindingRule.MicrocksLabel, value));
        var byMapping = mapped
            .Where(flow => flow.ApiName.Trim() == api.Name.Value && flow.ApiVersion.Trim() == api.Version.Value)
            .Select(flow => flow.Service)
            .Where(Names)
            .Select(service => Correspondence(BindingRule.TeamMapping, service));
        return new Correspondences(byName.Concat(byLabel).Concat(byMapping).Distinct().ToList());
    }

    private static Correspondence Correspondence(BindingRule rule, string name) => new(rule, new FlowName(name.Trim()));

    /// <summary>Whether that value names a flow: not blank, at most <see cref="Longest"/> characters.</summary>
    private static bool Names(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= Longest;

    /// <summary>The labels of the imported APIs, the list read without blocking.</summary>
    internal static async ValueTask<Dictionary<ApiIdentity, IReadOnlyList<string>>> LabelsOfAsync(
        Func<CancellationToken, ValueTask<IReadOnlyList<ImportedApi>>> importedApis, CancellationToken cancellationToken)
    {
        try
        {
            return Labels(await importedApis(cancellationToken));
        }
        catch (MicrocksUnavailableException)
        {
            return [];
        }
    }

    private static Dictionary<ApiIdentity, IReadOnlyList<string>> Labels(IReadOnlyList<ImportedApi> imported)
    {
        var labels = new Dictionary<ApiIdentity, IReadOnlyList<string>>();
        foreach (var api in imported)
        {
            labels.TryAdd(api.Api, api.Labels);
        }
        return labels;
    }
}
