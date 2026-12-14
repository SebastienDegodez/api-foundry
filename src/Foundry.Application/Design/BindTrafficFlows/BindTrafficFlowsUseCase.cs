using Foundry.Application.Shared.Design;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.TrafficFlowBindingsViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// The flows a team space observes, each bound to its contract or listed unmatched (E2.4, §14): the exchanges the team
/// space keeps (<c>ListObservedExchanges</c>), grouped by the key of their service (<see cref="FlowName"/>:
/// <c>Orders_Svc</c> and <c>orders-svc</c> are one flow, named as first observed) in the order they first appeared, each
/// flow bound by the <see cref="TrafficFlows"/> of the team space or listed unmatched, the host of its first exchange
/// beside; at most <see cref="TrafficFlowBindingsViewModel.Listed"/> unmatched flows and as many flows per API are listed,
/// the others counted. An exchange without a service belongs to no flow. Observed names are compared as text, never run as
/// a pattern. The exchanges a Collector exported without a service are counted apart: no rule binds them. Reads only.
/// </summary>
public sealed class BindTrafficFlowsUseCase(
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IMicrocksContractsGateway microcks,
    ITrafficMappings mappings,
    IObservedExchanges observedExchanges)
{
    public async ValueTask<TrafficFlowBindingsViewModel> BindAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var read = await TeamRestContracts.OfAsync(await teamContracts.OfAsync(teamSpaceId, cancellationToken), contractReader.ReadAsync, cancellationToken);
        var labels = await TrafficFlows.LabelsOfAsync(microcks.ImportedApisAsync, cancellationToken);
        var mapped = await mappings.OfAsync(teamSpaceId, cancellationToken);
        var table = TrafficFlows.TableOf(teamSpaceId, read, labels, mapped.Flows);
        var byKey = new OrderedDictionary<string, Flow>(StringComparer.Ordinal);
        var observed = await observedExchanges.ListAsync(teamSpaceId, cancellationToken);
        foreach (var exchange in observed.Where(exchange => exchange.Service is not null))
        {
            Grouped(byKey, new FlowName(exchange.Service!), exchange);
        }
        var bound = new OrderedDictionary<ApiIdentity, List<BoundFlowView>>();
        var unmatched = new List<UnmatchedFlowView>();
        // A source that did not answer may hold the API a line names: no line is said to name an unknown API then.
        var unknownApis = read.Unreached.Count == 0 ? TrafficFlows.UnknownApis(mapped, table) : new Dictionary<string, string>();
        foreach (var flow in byKey.Values)
        {
            Place(table.Bind(flow.Name), flow, bound, unmatched, unknownApis);
        }
        return new TrafficFlowBindingsViewModel(
            [.. table.Stream().Select(api => View(api, bound.GetValueOrDefault(api.Api) ?? []))],
            [.. unmatched.Take(Listed)],
            Unlisted(unmatched),
            observed.Count(exchange => exchange.Service is null && !exchange.Recorded),
            [.. read.Unreached]);
    }

    private static void Grouped(OrderedDictionary<string, Flow> byKey, FlowName name, ObservedExchange exchange)
    {
        if (!byKey.TryGetValue(name.Key, out var flow))
        {
            byKey.Add(name.Key, flow = new Flow(name, []));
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
            [.. api.Correspondences.Stream().Select(correspondence => new CorrespondenceView(correspondence.Rule.Identifier(), correspondence.Name.Key))],
            [.. bound.Take(Listed)],
            Unlisted(bound));

    /// <summary>The exchanges of one flow: the services whose names read the same key, named as the first of them was observed.</summary>
    private sealed record Flow(FlowName Name, List<ObservedExchange> Exchanges);
}
