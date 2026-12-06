using System.Globalization;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.ContractCoverageViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// The coverage of each contract the team space owns or shares (E2.18, E2.10; §11 Isolation, API ownership rule), an API
/// in both sources being one, its repository's first, measured by <see cref="TrafficCoverage"/> against the calls it may
/// take, as <see cref="TrafficCalls"/> reads them: those of the flows a rule binds to it (<see cref="TrafficFlows"/>, E2.4),
/// and those of unmatched or unnamed flows, which count only for the operations their path matches. The pattern of an
/// undocumented path is the one the Sources screen shows (<see cref="PathPatterns"/>, E2.8, E2.12), computed once and only
/// when a bound call matches no operation. The query parameters a contract declares as API keys
/// (<see cref="IContractServers"/>, E2.17) carry a credential: never listed, as Traffic observation's. The window is what
/// Traffic observation kept complete, at most the team's retention. Another team's API is never measured; a contract
/// whose measure fails is listed with the omission <c>unmeasured</c> and nothing else. At most
/// <see cref="ContractCoverageViewModel.MostApis"/> contracts are measured, in the order they are read, the others counted.
/// Computed when read: nothing is written, no alert is raised.
/// </summary>
public sealed class MeasureContractCoverageUseCase
{
    private readonly TrafficCalls traffic;
    private readonly Readers readers;

    public MeasureContractCoverageUseCase(
        TrafficFlows flows,
        ListObservedExchangesUseCase observedExchanges,
        PathPatterns patterns,
        IPathDecisionJournalGateway pathDecisions,
        RetrieveObservationWindowUseCase window,
        IContractServers servers)
    {
        traffic = new TrafficCalls(flows, observedExchanges, pathDecisions);
        readers = new Readers(patterns, window, servers);
    }

    public ContractCoverageViewModel Handle(MeasureContractCoverageQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var observed = traffic.Of(teamSpaceId);
        var lazy = new Lazy<Func<ObservedPath, DecidedPattern>>(() => readers.Patterns.Decided(teamSpaceId));
        var paths = new PathReading(observed.Decisions, path => lazy.Value(path));
        var measured = new HashSet<ApiIdentity>();
        var admitted = observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => query.Only is null || query.Only.Equals(contract.Contract.Api))
            .Where(contract => measured.Add(contract.Contract.Api))
            .ToList();
        ValueList<ApiCoverage> apis = [.. admitted.Take(MostApis).Select(contract => Coverage(contract, observed, paths))];
        var kept = readers.Window.Retrieve(teamSpaceId);
        return new ContractCoverageViewModel(kept.Days, kept.Hours, apis, admitted.Count - apis.Count, observed.Read.Unreached);
    }

    private ApiCoverage Coverage(TeamRestContracts.ReadContract contract, TrafficCalls.Observed observed, PathReading paths)
    {
        var api = contract.Contract.Api;
        try
        {
            var calls = new CoverageCalls(observed.Exchanges
                .Where(exchange => exchange.Api is null || api.Equals(exchange.Api))
                .Select(exchange => new CoverageCall(
                    TrafficCalls.Call(exchange.Exchange), exchange.Api is null ? CallAttachment.Unbound : CallAttachment.Bound)));
            var report = new TrafficCoverage(contract.Contract, new CoverageReading(paths, new HiddenParameters(Hidden(contract))))
                .Measure(calls);
            return View(api, contract.Source, report);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return new ApiCoverage(api.Name.Value, api.Version.Value, contract.Source, 0, [], [], [], [new OmittedView(Unmeasured, 1)]);
        }
    }

    /// <summary>The names that always carry a credential and those the contract declares as API keys.</summary>
    private IEnumerable<string> Hidden(TeamRestContracts.ReadContract contract) =>
        CredentialParameters.Names().Concat(readers.Servers.QueryKeysOf(contract.Document));

    private static ApiCoverage View(ApiIdentity api, string source, TrafficCoverageReport report) =>
        new(
            api.Name.Value,
            api.Version.Value,
            source,
            report.Calls,
            [.. report.Findings.Operations.Unobserved.Select(operation => new UnobservedView(operation.Value, NotReported))],
            [.. report.Findings.Operations.Undocumented.Select(View)],
            [.. report.Findings.Parameters.Select(parameter => new UndocumentedParameterView(
                parameter.Key.Operation.Value, parameter.Key.Name, parameter.Presence.Present, parameter.Presence.Of))],
            [.. report.Omissions.Made().Select(omission => new OmittedView(omission.Key.Code(), omission.Value))]);

    private static UndocumentedOperationView View(UndocumentedOperation undocumented)
    {
        var operation = undocumented.Operation.Operation;
        return new UndocumentedOperationView(
            operation.Method,
            operation.Pattern.Text(),
            PlainText.LowerCaseRoot(undocumented.Operation.Status.ToString()),
            [.. operation.Pattern.NamedSegments().Select(segment => segment.Name.Value)],
            undocumented.Calls,
            undocumented.Statuses.MostFrequent().ToString(CultureInfo.InvariantCulture),
            ProposeAddition);
    }

    /// <summary>What the measure reads besides the traffic: the path patterns, the observation window and the contracts' servers.</summary>
    private sealed record Readers(PathPatterns Patterns, RetrieveObservationWindowUseCase Window, IContractServers Servers);
}
