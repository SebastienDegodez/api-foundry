using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The correspondences a team space binds its flows by (E2.4, §14): each contract it owns or shares (§11 Isolation, API
/// ownership rule), read through <c>ListTeamContracts</c>, an API in both sources being one API, with its name, its
/// Microcks labels <see cref="Label"/>, <see cref="HostLabel"/> and <see cref="VersionLabel"/> and the lines of its
/// <c>.foundry/mappings.yaml</c> that name it by its name and version. An API that declares a host or a version is bound
/// by all its labels say, never by its name alone, which still counts beside the same name of another version. Another team's API is never a correspondence. A label or a mapping value
/// longer than <see cref="Longest"/> characters names nothing; while Microcks does not answer, no label binds. Reads only:
/// the reads come through <see cref="TrafficReads"/>, holds no port.
/// </summary>
internal static class TrafficFlows
{
    internal const string Label = "foundry-service-name";
    internal const string HostLabel = "foundry-service-host";
    internal const string VersionLabel = "foundry-service-version";
    internal const int Longest = 255;

    /// <summary>The table of these contracts, bound by the Microcks labels and the mapping lines read; pure.</summary>
    internal static CorrespondenceTable TableOf(
        TeamSpaceId teamSpaceId,
        IEnumerable<(ApiIdentity Api, ApiOwner Owner)> contracts,
        IReadOnlyDictionary<ApiIdentity, IReadOnlyList<string>> labels,
        IReadOnlyList<MappedFlows.MappedFlow> mapped) =>
        new(contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Select(contract => contract.Api)
            .Distinct()
            .Select(api => new ApiCorrespondences(api, Correspondences(api, labels, mapped)))
            .ToList());

    /// <summary>
    /// The lines of the team's <c>.foundry/mappings.yaml</c> that name an API these are not (another team's, or
    /// none Foundry knows), by the key of their service: the API as the line writes it, <c>Shop API 1.0</c>. They bind
    /// nothing; the unmatched flow says so.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> UnknownApis(MappedFlows mapped, IEnumerable<ApiCorrespondences> apis)
    {
        var known = apis.Select(api => api.Api.Name.Value + " " + api.Api.Version.Value).ToHashSet(StringComparer.Ordinal);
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
        var byMapping = mapped
            .Where(flow => flow.ApiName.Trim() == api.Name.Value && flow.ApiVersion.Trim() == api.Version.Value)
            .Select(flow => flow.Service)
            .Where(Names)
            .Select(service => Correspondence(BindingRule.TeamMapping, service));
        return new Correspondences(Own(api, labels.GetValueOrDefault(api, [])).Concat(byMapping).Distinct().ToList());
    }

    /// <summary>
    /// What binds a flow to the API by itself: its name, then its label <see cref="Label"/>; when it declares a host or a
    /// version, only its labels together, and nothing when one of them is too long to be compared. A URL declares no host.
    /// </summary>
    private static IEnumerable<Correspondence> Own(ApiIdentity api, IReadOnlyList<string> labels)
    {
        var service = Values(labels, Label).FirstOrDefault();
        var host = Values(labels, HostLabel).FirstOrDefault(value => FlowHost.Read(value) is not null);
        var version = Values(labels, VersionLabel).FirstOrDefault();
        if (host is null && version is null)
        {
            return Values(labels, Label).Where(Names).Select(value => Correspondence(BindingRule.MicrocksLabel, value))
                .Prepend(Correspondence(BindingRule.ServiceName, api.Name.Value));
        }

        return new[] { service, host, version }.OfType<string>().All(Names)
            ? [new Correspondence(BindingRule.MicrocksLabel, FlowIdentity.Of(service, host, version).DeclaredBy(api))]
            : [];
    }

    /// <summary>The values of that label, none when it is absent or blank.</summary>
    private static IEnumerable<string> Values(IReadOnlyList<string> labels, string key) =>
        labels.Where(label => label.StartsWith(key + "=", StringComparison.Ordinal))
            .Select(label => label[(key.Length + 1)..])
            .Where(value => !string.IsNullOrWhiteSpace(value));

    private static Correspondence Correspondence(BindingRule rule, string name) => new(rule, new FlowName(name.Trim()));

    /// <summary>Whether that value names a flow: not blank, at most <see cref="Longest"/> characters.</summary>
    private static bool Names(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= Longest;

    /// <summary>The labels of the imported APIs, and the refusal of Microcks when it did not give them.</summary>
    internal sealed record MicrocksLabels(IReadOnlyDictionary<ApiIdentity, IReadOnlyList<string>> ByApi, MicrocksUnavailableException? Refusal);

    /// <summary>The labels of the imported APIs, the list read without blocking; none while Microcks does not answer.</summary>
    internal static async ValueTask<MicrocksLabels> LabelsOfAsync(
        Func<CancellationToken, ValueTask<IReadOnlyList<ImportedApi>>> importedApis, CancellationToken cancellationToken)
    {
        try
        {
            return new MicrocksLabels(Labels(await importedApis(cancellationToken)), null);
        }
        catch (MicrocksUnavailableException refusal)
        {
            return new MicrocksLabels(new Dictionary<ApiIdentity, IReadOnlyList<string>>(), refusal);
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
