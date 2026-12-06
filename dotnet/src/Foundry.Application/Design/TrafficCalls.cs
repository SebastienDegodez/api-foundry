using System.Globalization;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Test design's side of the Customer/Supplier relationship with Traffic observation (E2.3, E2.4): the contracts of a team
/// space (<c>ListTeamContracts</c>), the exchanges it keeps, read through <c>ListObservedExchanges</c>, each with the API
/// its flow is bound to (<see cref="TrafficFlows"/>), and the path decisions of its people (E2.12). The calls of a flow
/// bound to an API reach that API only; those of an unmatched flow, or without a service, every API. Reads only.
/// </summary>
internal sealed class TrafficCalls(
    TrafficFlows flows, ListObservedExchangesUseCase observedExchanges, IPathDecisionJournalGateway pathDecisions)
{
    private const string ContentType = "content-type";
    private static readonly MediaType Json = new("application/json");

    /// <summary>What the team space observed, read once.</summary>
    internal Observed Of(TeamSpaceId teamSpaceId)
    {
        var read = flows.Contracts(teamSpaceId);
        var table = flows.Table(teamSpaceId, read);
        var bindings = new Dictionary<string, ApiIdentity?>(StringComparer.Ordinal);
        IReadOnlyList<FlowExchange> exchanges =
            [.. observedExchanges.List(teamSpaceId).Select(exchange => new FlowExchange(BoundApi(bindings, table, exchange.Service), exchange))];
        var decisions = new PathDecisions(pathDecisions.Decisions(teamSpaceId).Select(decided => decided.Decision));
        return new Observed(read, exchanges, decisions);
    }

    /// <summary>The API the flow of that service is bound to, bound once per service; none when unmatched or unnamed.</summary>
    private static ApiIdentity? BoundApi(Dictionary<string, ApiIdentity?> bindings, CorrespondenceTable table, string? service)
    {
        if (service is null)
        {
            return null;
        }
        if (!bindings.TryGetValue(service, out var api))
        {
            bindings[service] = api = table.Bind(new FlowName(service))?.Api;
        }
        return api;
    }

    /// <summary>One exchange as Test design reads it: its request and its response.</summary>
    internal static ObservedCall Call(ObservedExchange exchange) =>
        new(
            new ObservedRequest(
                new CallTarget(exchange.Method, exchange.Path),
                new ObservedInput(exchange.Query ?? string.Empty, Body(exchange.RequestBody, exchange.RequestHeaders))),
            new ObservedResponse(
                exchange.Status.ToString(CultureInfo.InvariantCulture), Body(exchange.ResponseBody, exchange.ResponseHeaders)));

    private static ObservedBody? Body(string? content, IReadOnlyDictionary<string, string> headers)
    {
        var name = headers.TryGetValue(ContentType, out var header) ? PlainText.Strip(header.Split(';', 2)[0]) : string.Empty;
        var type = name.Length == 0 ? Json : new MediaType(name);
        return content is null ? null : new ObservedBody(content, type);
    }

    /// <summary>One exchange and the API its flow is bound to, none when unmatched or unnamed.</summary>
    internal sealed record FlowExchange(ApiIdentity? Api, ObservedExchange Exchange);

    /// <summary>The contracts read, the exchanges with their binding and the path decisions.</summary>
    internal sealed record Observed(TeamRestContracts.Read Read, IReadOnlyList<FlowExchange> Exchanges, PathDecisions Decisions)
    {
        /// <summary>
        /// The exchanges an API may take, in arrival order: those of the flows bound to it, and those of unmatched flows and
        /// unnamed exchanges, matched later by their path (E2.4).
        /// </summary>
        internal IEnumerable<ObservedExchange> ForApi(ApiIdentity api) =>
            Exchanges.Where(exchange => exchange.Api is null || api.Equals(exchange.Api)).Select(exchange => exchange.Exchange);
    }
}
