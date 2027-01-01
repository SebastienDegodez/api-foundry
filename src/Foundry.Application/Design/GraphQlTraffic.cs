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
    /// The candidates of each API whose flows hold calls of GraphQL (E2.3), and the calls that give none, by reason; the
    /// calls of a HAR file, which name no service, reach none.
    /// </summary>
    internal IEnumerable<ApiTrafficCandidates> Candidates(IReadOnlyList<ObservedExchange> exchanges, Func<SentGraphQl, CallReading<AskedGraphQl>> asked)
    {
        var binder = new FlowBinder(Table);
        var bound = exchanges.ToLookup(exchange => binder.Of(exchange)?.Api);
        return Apis.Select(api => Candidates(api, [.. bound[api.Contract.Api].Select(exchange => Call(exchange, asked))]))
            .Where(candidates => candidates.Cases.Stream().Any() || candidates.Unread.Count > 0);
    }

    private static ApiTrafficCandidates Candidates(Api api, IReadOnlyList<CallReading<ObservedGraphQl>> calls)
    {
        var read = api.Contract.CasesFor(calls.Select(call => call.Read).OfType<ObservedGraphQl>());
        return new ApiTrafficCandidates(api.Contract.Api, api.Source, api.Owner, api.Document, read.Cases)
        {
            Notices = api.Contract.NoticesOf(read.Cases),
            Unread = UnreadCalls.Counted(calls.Select(call => call.Reason).OfType<UnreadReason>().Concat(read.Unread)),
        };
    }

    private static CallReading<ObservedGraphQl> Call(ObservedExchange exchange, Func<SentGraphQl, CallReading<AskedGraphQl>> asked) =>
        GraphQlRequest.Of(TrafficCalls.Call(exchange)).Then(request => asked(request.Sent).Then<ObservedGraphQl>(query => new ObservedGraphQl(query, request)));

    /// <summary>A GraphQL API: its source, its owner, its schema as written and as read.</summary>
    internal sealed record Api(string Source, ApiOwner Owner, ContractDocument Document, GraphQlContract Contract);
}
