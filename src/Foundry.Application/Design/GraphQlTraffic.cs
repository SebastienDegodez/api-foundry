using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The GraphQL APIs of a team space and the table that binds its flows to them (E2.4), by the rules of the REST ones
/// (<see cref="TrafficFlows"/>). The table is one of its own: a GraphQL API never takes a flow from a REST one nor makes its name
/// ambiguous, and a service that serves both reaches both, each API keeping the calls it recognises. Holds no port.
/// </summary>
internal sealed record GraphQlTraffic(IReadOnlyList<GraphQlTraffic.Api> Apis, CorrespondenceTable Table)
{
    /// <summary>
    /// The candidates of each API whose flows hold calls of GraphQL (E2.3); the calls of a HAR file, which name no service, reach none.
    /// </summary>
    internal IEnumerable<ApiTrafficCandidates> Candidates(IReadOnlyList<ObservedExchange> exchanges, Func<SentGraphQl, AskedGraphQl?> asked)
    {
        var binder = new FlowBinder(Table);
        var bound = exchanges.ToLookup(exchange => binder.Of(exchange)?.Api);
        return Apis.Select(api => (Api: api, Cases: api.Contract.CasesFor(Calls(bound[api.Contract.Api], asked))))
            .Select(found => new ApiTrafficCandidates(found.Api.Contract.Api, found.Api.Source, found.Api.Owner, found.Api.Document, found.Cases) { Notices = found.Api.Contract.NoticesOf(found.Cases) })
            .Where(candidates => candidates.Cases.Stream().Any());
    }

    private static IEnumerable<ObservedGraphQl> Calls(IEnumerable<ObservedExchange> exchanges, Func<SentGraphQl, AskedGraphQl?> asked) =>
        from exchange in exchanges
        let request = GraphQlRequest.Of(TrafficCalls.Call(exchange))
        where request is not null
        let query = asked(request.Sent)
        where query is not null
        select new ObservedGraphQl(query, request);

    /// <summary>A GraphQL API: its source, its owner, its schema as written and as read.</summary>
    internal sealed record Api(string Source, ApiOwner Owner, ContractDocument Document, GraphQlContract Contract);
}
