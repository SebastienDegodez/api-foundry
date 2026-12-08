using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The calls of one operation of a consolidated document, in arrival order, and what they give: each path parameter of
/// its pattern, required, a string; each query parameter observed, required when every call carried it, a string; its
/// request body, required when every call carried one; each response status, at most <see cref="Statuses"/> in the order
/// they came, the calls of the others counted, with the media type of its first body. The counts of calls stay out of
/// the document, in the report: the same calls give the same document. Headers are not consolidated.
/// </summary>
public sealed record OperationCalls(TrafficOperation Operation, ValueList<ObservedCall> Calls)
{
    internal const int Statuses = 10;
    private const string Request = "request";
    private const string Response = "response ";
    private const string Content = "content";
    private const string Required = "required";
    private const string Schema = "schema";
    private const string OctetStream = "application/octet-stream";
    private const string MediaTypeCharacters = "abcdefghijklmnopqrstuvwxyz0123456789!#$&^_.+-/";
    private const int LongestMediaType = 127;

    internal ConsolidatedOperation Consolidated(HiddenParameters hidden, Allowance document, Omissions omissions)
    {
        var budget = new InferenceBudget(document, omissions);
        var fields = new List<InferredField>();
        var node = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal);
        List<IDocumentNode> parameters = [.. PathParameters(), .. QueryParameters(hidden, budget, fields)];
        if (parameters.Count > 0)
        {
            node["parameters"] = new DocumentSequence([.. parameters]);
        }

        if (RequestBody(budget, fields) is { } body)
        {
            node["requestBody"] = body;
        }

        node["responses"] = Responses(budget, fields);
        return new ConsolidatedOperation(this, new OperationInference(new DocumentMapping(node), [.. fields]));
    }

    internal static DocumentMapping Parameter(string name, string place, bool required) =>
        new(new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal)
        {
            ["name"] = Documents.Text(name),
            ["in"] = Documents.Text(place),
            [Required] = new DocumentFlag(required),
            [Schema] = Documents.Mapping("type", Documents.Text("string")),
        });

    private IEnumerable<IDocumentNode> PathParameters() =>
        Operation.Pattern.NamedSegments().Select(segment => (IDocumentNode)Parameter(segment.Name.Value, "path", true));

    private List<IDocumentNode> QueryParameters(HiddenParameters hidden, InferenceBudget budget, List<InferredField> fields)
    {
        var query = new QueryTally(hidden);
        foreach (var call in Calls)
        {
            query.Add(call, budget);
        }

        fields.AddRange(query.Fields(Calls.Count));
        return [.. query.Parameters(Calls.Count)];
    }

    private DocumentMapping? RequestBody(InferenceBudget budget, List<InferredField> fields)
    {
        List<ObservedBody> bodies = [.. Calls.Select(call => call.Request.Input.Body).OfType<ObservedBody>()];
        return bodies.Count == 0
            ? null
            : Documents.Mapping(Required, new DocumentFlag(bodies.Count == Calls.Count), Content, Contents(Request, bodies, budget, fields));
    }

    private DocumentMapping Responses(InferenceBudget budget, List<InferredField> fields)
    {
        var statuses = Calls.Select(call => call.Response).GroupBy(response => response.Status, StringComparer.Ordinal).ToList();
        var responses = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal);
        foreach (var status in statuses.Take(Statuses))
        {
            responses[status.Key] = ResponseNode(status.Key, [.. status], budget, fields);
        }

        budget.Omit(Omission.Status, statuses.Skip(Statuses).Sum(status => status.Count()));
        return new DocumentMapping(responses);
    }

    private static DocumentMapping ResponseNode(string status, List<ObservedResponse> responses, InferenceBudget budget, List<InferredField> fields)
    {
        var entries = new OrderedDictionary<string, IDocumentNode>(StringComparer.Ordinal) { ["description"] = Documents.Text("Observed response") };
        List<ObservedBody> bodies = [.. responses.Select(response => response.Body).OfType<ObservedBody>()];
        if (bodies.Count > 0)
        {
            entries[Content] = Contents(Response + status, bodies, budget, fields);
        }

        return new DocumentMapping(entries);
    }

    /// <summary>The content of the bodies of one place, inferred, its fields listed.</summary>
    private static DocumentMapping Contents(string place, List<ObservedBody> bodies, InferenceBudget budget, List<InferredField> fields)
    {
        var root = SchemaInferenceV1.Inferred(bodies, budget);
        root.Unlisted(new SchemaPath(place, string.Empty), fields);
        budget.Omit(Omission.Name, root.HiddenNames());
        return Documents.Mapping(MediaTypeOf(bodies[0].MediaType), Documents.Mapping(Schema, root.Schema()));
    }

    /// <summary>
    /// The media type as a document names it: without its parameters, in lower case; <c>application/octet-stream</c>
    /// when it is not one.
    /// </summary>
    private static string MediaTypeOf(MediaType observed)
    {
        string type = observed.Value.Split(';', 2)[0].Trim().ToLowerInvariant();
        bool valid = type.Length <= LongestMediaType && type.IndexOf('/', StringComparison.Ordinal) > 0
            && type.All(character => MediaTypeCharacters.Contains(character, StringComparison.Ordinal));
        return valid ? type : OctetStream;
    }
}
