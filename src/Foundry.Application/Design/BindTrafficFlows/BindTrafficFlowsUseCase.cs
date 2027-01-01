using Foundry.Application.Shared;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.TrafficFlowBindingsViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// The flows a team space observes, each bound to its contract or listed unmatched (E2.4, §14): the exchanges the team
/// space keeps (<c>ListObservedExchanges</c>), grouped by the key of their service (<see cref="FlowName"/>:
/// <c>Orders_Svc</c> and <c>orders-svc</c> are one flow, named as first observed) in the order they first appeared, each
/// flow bound by the <see cref="TrafficFlows"/> of the team space or listed unmatched, one row per
/// host, so that a person sees which one to label; the calls of one service whose hosts or versions bind them to several
/// APIs are listed under each, those left unmatched apart (<see cref="FlowBinder"/>); at most <see cref="TrafficFlowBindingsViewModel.Listed"/> unmatched flows
/// and as many flows per API are listed, the others counted. An exchange a Collector exported without a service is listed
/// under its host when a label binds it, and counted apart otherwise. Observed names are compared as text, never run as a
/// pattern. The GraphQL APIs come after the REST ones (<see cref="GraphQlTraffic"/>): a flow both bind is listed under the REST one.
/// Reads only.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class BindTrafficFlowsUseCase(ITrafficDesignSources sources, IGraphQlTrafficSources graphQl, IUserAuthorization user)
{
    public async ValueTask<TrafficFlowBindingsViewModel> BindAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        var read = await TeamRestContracts.OfAsync(await sources.ContractsAsync(teamSpaceId, cancellationToken), sources.ReadAsync, cancellationToken);
        var labels = await TrafficFlows.LabelsOfAsync(sources.ImportedApisAsync, cancellationToken);
        var mapped = await sources.MappingsAsync(teamSpaceId, cancellationToken);
        var table = TrafficFlows.TableOf(teamSpaceId, read.Owned(), read.Told(labels), mapped.Flows);
        var graphQlTable = (await GraphQlTrafficReads.Of(graphQl).TrafficAsync(teamSpaceId, read, mapped.Flows, cancellationToken)).Table;
        IReadOnlyList<ApiCorrespondences> apis = [.. table.Stream(), .. graphQlTable.Stream()];
        var binder = new FlowBinder(table);
        var graphQlBinder = new FlowBinder(graphQlTable);
        var flows = new OrderedDictionary<FlowKey, Flow>();
        var names = new Dictionary<string, FlowName>(StringComparer.Ordinal);
        var unnamed = 0;
        foreach (var exchange in await sources.ExchangesAsync(teamSpaceId, cancellationToken))
        {
            var binding = binder.Of(exchange) ?? graphQlBinder.Of(exchange);
            if (exchange.Service is null && binding is null)
            {
                unnamed += exchange.Recorded ? 0 : 1;
                continue;
            }
            // Only a label that declares the host binds a call no service named.
            var name = new FlowName(exchange.Service ?? exchange.Host!);
            names.TryAdd(name.Key, name);
            Grouped(flows, names[name.Key], binding, exchange);
        }
        var bound = new OrderedDictionary<ApiIdentity, List<BoundFlowView>>();
        var unmatched = new List<UnmatchedFlowView>();
        // A source that did not answer may hold the API a line names: no line is said to name an unknown API then.
        var unknownApis = read.Unreached.Count == 0 ? TrafficFlows.UnknownApis(mapped, apis) : new Dictionary<string, string>();
        foreach (var (key, flow) in flows)
        {
            Place(key.Binding, flow, bound, unmatched, unknownApis);
        }
        return new TrafficFlowBindingsViewModel(
            [.. apis.Select(api => View(api, bound.GetValueOrDefault(api.Api) ?? []))],
            // The first host of each service before the further ones: a service on many hosts leaves the later services in the list.
            [.. unmatched.DistinctBy(flow => flow.Service).Union(unmatched).Take(Listed)],
            Unlisted(unmatched),
            unnamed,
            [.. read.Unreached]);
    }

    private static void Grouped(
        OrderedDictionary<FlowKey, Flow> flows, FlowName name, FlowBinding? binding, ObservedExchange exchange)
    {
        var key = new FlowKey(name.Key, binding, binding is null ? FlowHost.Read(exchange.Host)?.Value ?? exchange.Host : null);
        if (!flows.TryGetValue(key, out var flow))
        {
            flows.Add(key, flow = new Flow(name, []));
        }
        flow.Exchanges.Add(exchange);
    }

    private static void Place(
        FlowBinding? binding,
        Flow flow,
        OrderedDictionary<ApiIdentity, List<BoundFlowView>> bound,
        List<UnmatchedFlowView> unmatched,
        IReadOnlyDictionary<string, string> unknownApis)
    {
        if (binding is null)
        {
            unmatched.Add(new UnmatchedFlowView(
                flow.Name.Value, flow.Exchanges[0].Host, flow.Exchanges.Count, unknownApis.GetValueOrDefault(flow.Name.Key)));
            return;
        }
        if (!bound.TryGetValue(binding.Api, out var flows))
        {
            bound.Add(binding.Api, flows = []);
        }
        flows.Add(new BoundFlowView(flow.Name.Value, binding.Rule.Identifier(), flow.Exchanges.Count));
    }

    private static int Unlisted<T>(IReadOnlyCollection<T> flows) => Math.Max(0, flows.Count - Listed);

    private static ApiCorrespondenceView View(ApiCorrespondences api, List<BoundFlowView> bound) =>
        new(
            api.Api.Name.Value,
            api.Api.Version.Value,
            [.. api.Correspondences.Stream().SelectMany(Views)],
            [.. bound.Take(Listed)],
            Unlisted(bound));

    /// <summary>What one correspondence asks for, each part on its own: the service, then the host and the version it declares.</summary>
    private static IEnumerable<CorrespondenceView> Views(Correspondence correspondence)
    {
        var (service, traits) = correspondence.Flow;
        if (service is not null)
        {
            yield return new CorrespondenceView(correspondence.Rule.Identifier(), service.Key);
        }
        if (traits.Host is not null)
        {
            yield return new CorrespondenceView(CorrespondenceView.Host, traits.Host.Value);
        }
        if (traits.Version is not null)
        {
            yield return new CorrespondenceView(CorrespondenceView.Version, traits.Version.Value);
        }
    }

    /// <summary>What makes one row: the service, what binds it, and the host of the calls nothing binds, as hosts are compared.</summary>
    private sealed record FlowKey(string Service, FlowBinding? Binding, string? UnmatchedHost);

    /// <summary>
    /// The exchanges of one flow bound alike: the services whose names read the same key, named as the first of them was
    /// observed on any host, or the host of the calls no service named.
    /// </summary>
    private sealed record Flow(FlowName Name, List<ObservedExchange> Exchanges);
}
