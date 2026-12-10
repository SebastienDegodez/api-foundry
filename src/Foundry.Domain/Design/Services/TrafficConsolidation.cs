using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The OpenAPI 3.1 document consolidated from the calls of one flow without contract (E2.4): each call whose pattern a
/// person confirmed or corrected becomes a call of the operation <c>METHOD pattern</c>, in the order their first call
/// arrived, at most <see cref="Operations"/>, the calls of the others counted as left out, as those of a method OpenAPI
/// does not name; a call whose pattern is still proposed is held out, its pattern to confirm (E2.12). The bodies are
/// inferred by <c>schema.inference v1</c> within one budget. The document names, types and counts, never a value of the
/// traffic (§11 Données): the same calls give the same document.
/// </summary>
public sealed class TrafficConsolidation
{
    internal const int Operations = 100;
    internal const string Version = "3.1.0";

    private readonly string title;
    private readonly HiddenParameters hidden;

    public TrafficConsolidation(string title, HiddenParameters hidden)
    {
        this.title = title;
        this.hidden = hidden;
    }

    public ConsolidatedDocument Consolidate(IReadOnlyList<PatternedCall> calls)
    {
        // Stryker disable once Linq : a GroupBy group is never empty
        var toConfirm = calls.Where(call => !call.Decided())
            .GroupBy(call => call.Operation().Key(), StringComparer.Ordinal)
            .Select(group => new PatternToConfirm(group.First().Operation(), group.Count()));
        var decided = calls.Where(call => call.Decided()).ToList();
        var described = decided
            .GroupBy(call => call.Operation().Key(), StringComparer.Ordinal)
            .Select(group => new OperationCalls(group.First().Operation(), [.. group.Select(call => call.Call)]))
            .Where(operation => operation.Operation.Described())
            .Take(Operations)
            .ToList();
        int leftOut = decided.Count - described.Sum(operation => operation.Calls.Count);
        var omissions = new Omissions();
        var document = InferenceBudget.Document();
        ValueList<ConsolidatedOperation> consolidated = [.. described.Select(operation => operation.Consolidated(hidden, document, omissions))];
        return new ConsolidatedDocument(
            Document(consolidated),
            new ConsolidationReport(consolidated, new Unread(new PendingCalls([.. toConfirm], leftOut), omissions)));
    }

    private DocumentMapping Document(IEnumerable<ConsolidatedOperation> operations)
    {
        var paths = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal);
        foreach (var path in operations.GroupBy(operation => operation.Operation.Pattern.Text(), StringComparer.Ordinal))
        {
            paths[path.Key] = Methods(path);
        }

        return new DocumentMapping(new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal)
        {
            ["openapi"] = Documents.Text(Version),
            ["info"] = Info(),
            ["paths"] = new DocumentMapping(paths),
        });
    }

    /// <summary>The operations of one path by their method in lower case, the first of a method kept.</summary>
    private static DocumentMapping Methods(IEnumerable<ConsolidatedOperation> operations)
    {
        var methods = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal);
        foreach (var operation in operations)
        {
            methods.TryAdd(operation.Operation.Method.ToLowerInvariant(), operation.Inference.Node);
        }

        return new DocumentMapping(methods);
    }

    private DocumentMapping Info() =>
        new(new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal)
        {
            ["title"] = Documents.Text(title),
            ["version"] = Documents.Text("0.1.0"),
            ["description"] = Documents.Text(
                "Consolidated by Foundry from observed traffic (" + SchemaInferenceV1.Reference.Text() + ", " + PathNamingV2.Reference.Text() + ")."),
        });
}
