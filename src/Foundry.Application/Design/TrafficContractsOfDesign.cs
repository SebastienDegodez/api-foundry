using Foundry.Application.Design.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.Published.PublishedConsolidatedContract;

namespace Foundry.Application.Design;

/// <summary>
/// Implements <see cref="IDesignTrafficContracts"/> (E2.4, PRD §8): the exchanges of one flow of the team space
/// (<c>ListObservedExchanges</c>, the service names read as one by their key), each with the pattern its path takes in the
/// Sources screen (<see cref="PathPatternCatalog"/>), consolidated into an OpenAPI 3.1 document by <c>schema.inference v1</c>,
/// written by the <see cref="IGeneratedDocumentWriterGateway"/>. The calls a rule binds to one of the team's own or common
/// contracts are left out, and a flow whose every call is bound has a contract (<see cref="TrafficFlowBoundException"/>);
/// a flow the team space never observed is
/// <see cref="TrafficFlowNotFoundException"/>, another team's traffic never read (§11 Isolation). Reads only.
/// </summary>
public sealed class TrafficContractsOfDesign(
    ITrafficDesignSources sources,
    IPathPatternSources patterns,
    IGeneratedDocumentWriterGateway writer) : IDesignTrafficContracts
{
    private static readonly ValueList<string> Algorithms = new(new[] { SchemaInferenceV1.Reference.Text(), PathNamingV2.Reference.Text() });

    /// <summary>Consolidates the flow: the exchanges, the binding and the decided patterns read in turn, the document written.</summary>
    public async ValueTask<PublishedConsolidatedContract> ConsolidateAsync(TeamSpaceId teamSpaceId, string flowName, CancellationToken cancellationToken)
    {
        var flow = new FlowName(flowName.Trim());
        var reads = TrafficReads.Of(sources);
        var exchanges = (await reads.Exchanges(teamSpaceId, cancellationToken))
            .Where(exchange => exchange.Service is { } service && new FlowName(service).Key == flow.Key)
            .ToList();
        if (exchanges.Count == 0)
        {
            throw new TrafficFlowNotFoundException(flowName);
        }

        var binder = new FlowBinder(await reads.TableAsync(teamSpaceId, cancellationToken));
        var unmatched = exchanges.Where(exchange => binder.Of(exchange) is null).ToList();
        if (unmatched.Count == 0)
        {
            throw new TrafficFlowBoundException(flowName, [.. exchanges.Select(exchange => binder.Of(exchange)!.Api).Distinct()]);
        }

        var consolidated = Consolidated(unmatched, await PathReads.Of(patterns, sources.DecisionsAsync).DecidedAsync(teamSpaceId, cancellationToken));
        return View(flow, consolidated, await writer.WriteAsync(consolidated.Document, cancellationToken));
    }

    private static ConsolidatedDocument Consolidated(List<ObservedExchange> exchanges, Func<ObservedPath, DecidedPattern> decided) =>
        new TrafficConsolidation(exchanges[0].Service!, new HiddenParameters(CredentialParameters.Names()))
            .Consolidate([.. exchanges.Select(exchange => new PatternedCall(decided(new ObservedPath(exchange.Path)), TrafficCandidates.Call(exchange)))]);

    private static PublishedConsolidatedContract View(FlowName flow, ConsolidatedDocument consolidated, string document)
    {
        var report = consolidated.Report;
        return new PublishedConsolidatedContract(
            flow.Key,
            Algorithms,
            [.. report.Operations.Select(View)],
            [.. report.Pending.ToConfirm.Select(pattern => new PatternToConfirmView(pattern.Operation.Method, pattern.Operation.Pattern.Text(), pattern.Calls))],
            report.Pending.LeftOut,
            [.. report.Omissions.Made().Select(omission => new UnreadView(omission.Key.Code(), omission.Value))],
            document);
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
