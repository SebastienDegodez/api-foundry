using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The coverage of each contract the team space owns or shares (E2.18, E2.10; §11 Isolation, API ownership rule), an API
/// in both sources being one, its repository's first, measured by <see cref="TrafficCoverage"/> against the calls it may
/// take, as <see cref="TrafficCalls"/> reads them: those of the flows a rule binds to it (<see cref="TrafficFlows"/>, E2.4),
/// and the calls of an imported HAR file, which count only for the operations their path matches; an unmatched flow, or
/// a call exported without a service, counts for none. The pattern of an undocumented path is the one the Sources screen
/// shows (<see cref="PathPatternCatalog"/>, E2.8, E2.12), computed once and only when a bound call matches no operation. The
/// query parameters a contract declares as API keys (<see cref="IContractServers"/>, E2.17) carry a credential: never
/// listed, as Traffic observation's. The window is what Traffic observation kept complete, at most the team's retention.
/// Another team's API is never measured; a contract whose measure fails has no report. At most
/// <see cref="ContractCoverageViewModel.MostApis"/> contracts are measured, in the order they are read, the others counted.
/// Computed when read: nothing is written, no alert is raised. Domain types only: each reader shapes its own view.
/// </summary>
public sealed class ContractCoverage
{
    private readonly TrafficCalls traffic;
    private readonly Readers readers;

    public ContractCoverage(
        TrafficFlows flows,
        IObservedExchanges observedExchanges,
        IPathPatternSources patterns,
        IPathDecisionJournalGateway pathDecisions,
        IObservationWindows window,
        IContractServers servers)
    {
        traffic = new TrafficCalls(flows, observedExchanges, pathDecisions);
        readers = new Readers(patterns, pathDecisions, window, servers);
    }

    /// <summary>The contracts the team space measures, the window they cover and what was left out.</summary>
    internal MeasuredCoverage Measure(MeasureContractCoverageQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var observed = traffic.Of(teamSpaceId);
        var lazy = new Lazy<Func<ObservedPath, DecidedPattern>>(
            () => PathPatternCatalogs.Decided(readers.Patterns, readers.Decisions, teamSpaceId));
        var paths = new PathReading(observed.Decisions, path => lazy.Value(path));
        var measured = new HashSet<ApiIdentity>();
        var admitted = observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => query.Only is null || query.Only.Equals(contract.Contract.Api))
            .Where(contract => measured.Add(contract.Contract.Api))
            .ToList();
        ValueList<MeasuredApi> apis = [.. admitted.Take(ContractCoverageViewModel.MostApis).Select(contract => MeasureContract(contract, observed, paths))];
        var kept = readers.Window.Of(teamSpaceId);
        return new MeasuredCoverage(kept, apis, admitted.Count - apis.Count, observed.Read.Unreached);
    }

    private MeasuredApi MeasureContract(TeamRestContracts.ReadContract contract, TrafficCalls.Observed observed, PathReading paths)
    {
        try
        {
            var calls = new CoverageCalls(observed.Reaching(contract.Contract.Api)
                .Select(exchange => new CoverageCall(
                    TrafficCalls.Call(exchange.Exchange), exchange.Recorded() ? CallAttachment.Unbound : CallAttachment.Bound)));
            var report = new TrafficCoverage(contract.Contract, new CoverageReading(paths, new HiddenParameters(Hidden(contract))))
                .Measure(calls);
            return new MeasuredApi(contract, report);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return new MeasuredApi(contract, null);
        }
    }

    /// <summary>The names that always carry a credential and those the contract declares as API keys.</summary>
    private IEnumerable<string> Hidden(TeamRestContracts.ReadContract contract) =>
        CredentialParameters.Names().Concat(readers.Servers.QueryKeysOf(contract.Document));

    /// <summary>The window the traffic covers, the contracts measured (none when its measure failed) and what was not measured.</summary>
    internal sealed record MeasuredCoverage(
        ObservationWindow Window, ValueList<MeasuredApi> Apis, int ApisLeftOut, ValueList<string> Unreached);

    /// <summary>One contract measured: its read contract and its traffic report, none when its measure failed.</summary>
    internal sealed record MeasuredApi(TeamRestContracts.ReadContract Contract, TrafficCoverageReport? Report)
    {
        /// <summary>The operations its bound calls used and it does not document: none when its measure failed.</summary>
        internal IEnumerable<UndocumentedOperation> Undocumented() =>
            Report is null ? [] : Report.Findings.Operations.Undocumented;
    }

    /// <summary>What the measure reads besides the traffic: the path patterns' sources and journal, the window and the servers.</summary>
    private sealed record Readers(
        IPathPatternSources Patterns, IPathDecisionJournalGateway Decisions, IObservationWindows Window, IContractServers Servers);
}
