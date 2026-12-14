using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The coverage of each contract the team space owns or shares (E2.18, E2.10, E2.17; §11 Isolation, API ownership rule), an API
/// in both sources being one, its repository's first, measured by <see cref="TrafficCoverage"/> against the calls it may
/// take, as <see cref="TrafficCalls"/> reads them: those of the flows a rule binds to it (<see cref="TrafficFlows"/>, E2.4),
/// and the calls of an imported HAR file, which count only for the operations their path matches; an unmatched flow, or
/// a call exported without a service, counts for none. The pattern of an undocumented path is the one the Sources screen
/// shows (<see cref="PathPatternCatalog"/>, E2.8, E2.12), computed once and only when a bound call matches no operation. The
/// query parameters a contract declares as API keys (E2.17) carry a credential: never listed, as Traffic observation's. The
/// window is what Traffic observation kept complete, at most the team's retention. Another team's API is never measured;
/// a contract whose measure fails has no report. At most <see cref="ContractCoverageViewModel.MostApis"/> contracts are
/// measured, in the order they are read, the others counted. Computed when read: nothing is written, no alert is raised.
/// Holds no port: every read comes through <see cref="IContractCoverageSources"/>, in the order the measure needs them.
/// </summary>
internal static class ContractCoverage
{
    /// <summary>
    /// The contracts the team space measures, the window they cover and what was left out. The pattern of a path is read
    /// through <paramref name="patterns"/>: the caller passes a function computed at most once (a <c>Lazy</c>, its failure
    /// kept), so the first bound call that matches no operation computes it and the others reuse the outcome.
    /// </summary>
    internal static MeasuredCoverage Measure(
        MeasureContractCoverageQuery query, IContractCoverageSources sources, Func<ObservedPath, DecidedPattern> patterns)
    {
        var observed = Observed(sources, query.TeamSpaceId);
        return Measure(query, observed, sources.Window(query.TeamSpaceId), sources.QueryKeysOf, patterns);
    }

    /// <summary>The contracts measured from what was read already: the observed traffic, the window and the API keys of a contract.</summary>
    internal static MeasuredCoverage Measure(
        MeasureContractCoverageQuery query,
        TrafficCalls.Observed observed,
        ObservationWindow kept,
        Func<ContractDocument, IReadOnlyList<string>> queryKeysOf,
        Func<ObservedPath, DecidedPattern> patterns)
    {
        var teamSpaceId = query.TeamSpaceId;
        var paths = new PathReading(observed.Decisions, patterns);
        var measured = new HashSet<ApiIdentity>();
        var admitted = observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => query.Only is null || query.Only.Equals(contract.Contract.Api))
            .Where(contract => measured.Add(contract.Contract.Api))
            .ToList();
        var measuredApis = new List<MeasuredApi>();
        foreach (var contract in admitted.Take(ContractCoverageViewModel.MostApis))
        {
            measuredApis.Add(MeasureContract(queryKeysOf, contract, observed, paths));
        }
        ValueList<MeasuredApi> apis = [.. measuredApis];
        return new MeasuredCoverage(kept, apis, admitted.Count - apis.Count, observed.Read.Unreached);
    }

    /// <summary>What the team space observed, read once: its contracts, its table, its exchanges, then its path decisions.</summary>
    private static TrafficCalls.Observed Observed(IContractCoverageSources sources, TeamSpaceId teamSpaceId)
    {
        var read = TeamRestContracts.Of(sources.Contracts(teamSpaceId), sources.Read);
        var table = TrafficFlows.TableOf(
            teamSpaceId, read, TrafficFlows.LabelsOf(sources.ImportedApis), sources.Mappings(teamSpaceId).Flows);
        return TrafficCalls.Assemble(read, table, sources.Exchanges(teamSpaceId), sources.Decisions(teamSpaceId));
    }

    private static MeasuredApi MeasureContract(
        Func<ContractDocument, IReadOnlyList<string>> queryKeysOf, TeamRestContracts.ReadContract contract, TrafficCalls.Observed observed, PathReading paths)
    {
        try
        {
            var calls = new CoverageCalls(observed.Reaching(contract.Contract.Api)
                .Select(exchange => new CoverageCall(
                    TrafficCalls.Call(exchange.Exchange), exchange.Recorded() ? CallAttachment.Unbound : CallAttachment.Bound)));
            var report = new TrafficCoverage(contract.Contract, new CoverageReading(paths, new HiddenParameters(Hidden(queryKeysOf, contract))))
                .Measure(calls);
            return new MeasuredApi(contract, report);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return new MeasuredApi(contract, null);
        }
    }

    /// <summary>The names that always carry a credential and those the contract declares as API keys.</summary>
    private static IEnumerable<string> Hidden(Func<ContractDocument, IReadOnlyList<string>> queryKeysOf, TeamRestContracts.ReadContract contract) =>
        CredentialParameters.Names().Concat(queryKeysOf(contract.Document));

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
}
