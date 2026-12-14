using System.Globalization;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Test design's side of the Customer/Supplier relationship with Traffic observation (E2.3, E2.4): the contracts of a team
/// space (<c>ListTeamContracts</c>), the exchanges it keeps, read through <see cref="ITrafficDesignSources"/>, each with the
/// API its flow is bound to (<see cref="TrafficFlows"/>), and the path decisions of its people (E2.12). The calls of a flow
/// bound to an API reach that API only; those of a HAR file a person imported, kept to the hosts of the contracts, every
/// API. The calls of an unmatched flow, and those a Collector exported without a service, reach none: their paths may
/// match several contracts, so they wait until a person binds them (a mapping line or a Microcks label). Reads only.
/// </summary>
internal static class TrafficCalls
{
    private const string ContentType = "content-type";

    /// <summary>What the team space observed, read once: its contracts, its table, its exchanges, then its path decisions.</summary>
    internal static Observed Of(ITrafficDesignSources sources, TeamSpaceId teamSpaceId)
    {
        var read = TrafficFlows.Contracts(sources, teamSpaceId);
        var table = TrafficFlows.Table(sources, teamSpaceId, read);
        return Assemble(read, table, sources.Exchanges(teamSpaceId), sources.Decisions(teamSpaceId));
    }

    /// <summary>What the team space observed of these exchanges: those a count has not counted yet (FR-102).</summary>
    internal static Observed Of(ITrafficDesignSources sources, TeamSpaceId teamSpaceId, IReadOnlyList<ObservedExchange> observed)
    {
        var read = TrafficFlows.Contracts(sources, teamSpaceId);
        var table = TrafficFlows.Table(sources, teamSpaceId, read);
        return Assemble(read, table, observed, sources.Decisions(teamSpaceId));
    }

    /// <summary>What the team space observed, from the reads already made: each exchange bound to the API its flow is bound to.</summary>
    internal static Observed Assemble(
        TeamRestContracts.Read read,
        CorrespondenceTable table,
        IReadOnlyList<ObservedExchange> observed,
        IReadOnlyList<PathPatternDecided> decided)
    {
        var bindings = new Dictionary<string, ApiIdentity?>(StringComparer.Ordinal);
        IReadOnlyList<FlowExchange> exchanges =
            [.. observed.Select(exchange => new FlowExchange(BoundApi(bindings, table, exchange.Service), exchange))];
        var decisions = new PathDecisions(decided.Select(item => item.Decision));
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

    /// <summary>
    /// One exchange as the comparison with a contract reads it: its call and its trail, where it comes from (its trace and
    /// the service that called it, FR-303) and the names of its response headers in ordinal order, so that of more than
    /// <c>CallComparison.MostNames</c> names the first in that order are judged, whatever order the span lists them in
    /// (§11 Données).
    /// </summary>
    internal static ComparedCall Compared(ObservedExchange exchange) =>
        new(Call(exchange), new CallTrail(
            new CallOrigin(exchange.TraceId, CallerName.Read(exchange.Caller)),
            exchange.ResponseHeaders.Keys.Select(name => name.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal).ToValueList()));

    private static ObservedBody? Body(string? content, IReadOnlyDictionary<string, string> headers)
    {
        var name = headers.TryGetValue(ContentType, out var header) ? (header.Split(';', 2)[0]).Trim() : string.Empty;
        var type = new MediaType(name.Length == 0 ? "application/json" : name);
        return content is null ? null : new ObservedBody(content, type);
    }

    /// <summary>One exchange and the API its flow is bound to, none when unmatched or unnamed.</summary>
    internal sealed record FlowExchange(ApiIdentity? Api, ObservedExchange Exchange)
    {
        /// <summary>Whether a person imported it from a HAR file: it then reaches every API, by its path.</summary>
        internal bool Recorded() => Exchange.Recorded;

        /// <summary>The reach of the exchange: the API its flow is bound to, and whether it was recorded.</summary>
        internal ExchangeReach Reach => new(Api, Exchange.Recorded);

        /// <summary>Whether that API may take it: bound to it, or recorded. Any other call waits for a person to bind its flow.</summary>
        internal bool Reaches(ApiIdentity api) => Reach.Reaches(api);
    }

    /// <summary>The contracts read, the exchanges with their binding and the path decisions.</summary>
    internal sealed record Observed(TeamRestContracts.Read Read, IReadOnlyList<FlowExchange> Exchanges, PathDecisions Decisions)
    {
        /// <summary>
        /// The exchanges an API may take, in arrival order: those of the flows bound to it, and the recorded ones, matched
        /// later by their path (E2.4, E2.17). Never those of an unmatched flow nor those exported without a service.
        /// </summary>
        internal IEnumerable<FlowExchange> Reaching(ApiIdentity api) => Exchanges.Where(exchange => exchange.Reaches(api));

        /// <summary>The exchanges <see cref="Reaching"/> gives, without their binding.</summary>
        internal IEnumerable<ObservedExchange> ForApi(ApiIdentity api) => Reaching(api).Select(exchange => exchange.Exchange);
    }
}
