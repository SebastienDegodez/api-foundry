using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Test design's side of the Customer/Supplier relationship with Traffic observation (E2.3): the exchanges a team space
/// keeps, read through <c>ListObservedExchanges</c> and translated into Test design's own <see cref="ObservedCall"/>
/// values, become the candidate examples of each contract of the team space (<c>ListTeamContracts</c>) whose operations
/// they match, whichever team owns it: every team sees every API (API ownership rule). The calls of a flow bound to an
/// API (<see cref="TrafficFlows"/>, E2.4) reach that API only; those of an imported HAR file, every API their path
/// matches; those of an unmatched flow or exported without a service, none until a person binds them: another team's
/// API, which no flow is bound to, gets candidates from HAR files only. An API its repository holds is read from there first; a contract Foundry cannot read is left out.
/// Reads only.
/// </summary>
public sealed class TrafficCandidates
{
    private readonly TrafficCalls calls;

    public TrafficCandidates(TrafficFlows flows, IObservedExchanges observedExchanges, IPathDecisionJournalGateway pathDecisions)
    {
        calls = new TrafficCalls(flows, observedExchanges, pathDecisions);
    }

    /// <summary>
    /// The candidates of every API of the team space that some exchange matches, in the order of its contracts, and the
    /// sources that did not answer. A path a person kept fixed matches only an operation of that exact path (E2.12).
    /// </summary>
    public TrafficCandidateList Of(TeamSpaceId teamSpaceId)
    {
        var observed = calls.Of(teamSpaceId);
        var byApi = new OrderedDictionary<ApiIdentity, ApiTrafficCandidates>();
        foreach (var candidates in observed.Read.Contracts.Select(contract => new ApiTrafficCandidates(
            contract.Contract.Api,
            contract.Source,
            contract.Owner,
            contract.Document,
            new ObservedCalls(observed.ForApi(contract.Contract.Api).Select(TrafficCalls.Call)).CasesFor(contract.Contract, observed.Decisions))))
        {
            byApi.TryAdd(candidates.Api, candidates);
        }
        return new TrafficCandidateList(
            [.. byApi.Values.Where(candidates => candidates.Examples().Stream().Any())], [.. observed.Read.Unreached]);
    }

    /// <summary>
    /// The exchange as Test design reads it: its target, its query, its bodies with the media type of their
    /// <c>content-type</c> header, JSON when none.
    /// </summary>
    public static ObservedCall Call(ObservedExchange exchange) => TrafficCalls.Call(exchange);
}
