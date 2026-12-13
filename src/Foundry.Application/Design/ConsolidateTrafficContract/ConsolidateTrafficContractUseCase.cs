using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Shared.Design.ConsolidatedContractViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ConsolidateTrafficContractQuery"/> (E2.4, PRD §8): the exchanges of one flow of the team space
/// (<c>ListObservedExchanges</c>, the service names read as one by their key), each with the pattern its path takes in the
/// Sources screen (<see cref="PathPatternCatalog"/>), consolidated into an OpenAPI 3.1 document by <c>schema.inference v1</c>,
/// written by the <see cref="IGeneratedDocumentWriterGateway"/>. A flow a rule binds to one of the team's own or common
/// contracts has a contract (<see cref="TrafficFlowBoundException"/>); a flow the team space never observed is
/// <see cref="TrafficFlowNotFoundException"/>, another team's traffic never read (§11 Isolation). Reads only.
/// </summary>
public sealed class ConsolidateTrafficContractUseCase(
    TrafficFlows flows,
    IObservedExchanges observedExchanges,
    IPathPatternSources patterns,
    IPathDecisionJournalGateway journal,
    IGeneratedDocumentWriterGateway writer) : ITrafficContractConsolidation
{
    private static readonly ValueList<string> Algorithms = new(new[] { SchemaInferenceV1.Reference.Text(), PathNamingV2.Reference.Text() });

    public ConsolidatedContractViewModel Consolidate(ConsolidateTrafficContractQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var flow = new FlowName(query.Flow.Trim());
        var exchanges = observedExchanges.List(teamSpaceId)
            .Where(exchange => exchange.Service is { } service && new FlowName(service).Key == flow.Key)
            .ToList();
        if (exchanges.Count == 0)
        {
            throw new TrafficFlowNotFoundException(query.Flow);
        }

        if (flows.BindingOf(teamSpaceId, flow) is { } api)
        {
            throw new TrafficFlowBoundException(query.Flow, api);
        }

        var decided = PathPatternCatalogs.Decided(patterns, journal, teamSpaceId);
        var consolidated = new TrafficConsolidation(exchanges[0].Service!, new HiddenParameters(CredentialParameters.Names()))
            .Consolidate([.. exchanges.Select(exchange => new PatternedCall(decided(new ObservedPath(exchange.Path)), TrafficCandidates.Call(exchange)))]);
        var report = consolidated.Report;
        return new ConsolidatedContractViewModel(
            flow.Key,
            Algorithms,
            [.. report.Operations.Select(View)],
            [.. report.Pending.ToConfirm.Select(pattern => new PatternToConfirmView(pattern.Operation.Method, pattern.Operation.Pattern.Text(), pattern.Calls))],
            report.Pending.LeftOut,
            [.. report.Omissions.Made().Select(omission => new UnreadView(omission.Key.Code(), omission.Value))],
            writer.Write(consolidated.Document));
    }

    private static OperationView View(ConsolidatedOperation operation) =>
        new(operation.Operation.Method, operation.Operation.Pattern.Text(), operation.Count, [.. operation.Fields.Select(View)]);

    private static InferredFieldView View(InferredField field) =>
        new(
            field.At.Place,
            field.At.Path,
            field.Required(),
            field.Observation.Presence.Present,
            field.Observation.Presence.Of,
            [.. field.Observation.Shares.Shares.Select(share => new TypeCountView(share.Kind.Type(), share.Count))],
            field.Observation.Shares.Conflict());
}
