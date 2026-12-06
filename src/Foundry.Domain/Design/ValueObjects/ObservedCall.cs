namespace Foundry.Domain.Design;

/// <summary>
/// One call observed in traffic, as Test design reads it: its request and its response (E2.3). It becomes a candidate
/// example of the operation it matches; without its response body, a candidate marked incomplete.
/// </summary>
public sealed record ObservedCall(ObservedRequest Request, ObservedResponse Response)
{
    internal const string Incomplete = "IncompleteExchange";

    /// <summary>
    /// The candidate example of the call for the operation it matches, named <c>name</c>, labelled <c>traffic</c>: its path
    /// values and query as parameters, its bodies and status as they were observed, nothing else of the raw traffic (§11
    /// Données); noted <c>IncompleteExchange</c> on its response body when the call lacks it.
    /// </summary>
    internal Example Candidate(OperationMatch match, ExampleName name, ValueTraces outside)
    {
        var input = Request.Input;
        var example = new ExampleRequest(new ExampleParameters(Parameters(match)), input.Body?.Value());
        return new Example(
            new ExampleKey(match.Operation, name),
            ExampleLabel.Of(Technique.Traffic),
            new ExampleExchange(example, Response.Example()),
            outside.Noted(Notes()));
    }

    internal CallTarget Target() => Request.Target;

    internal string Status() => Response.Status;

    internal ResponseShape ResponseShape() => Response.Shape();

    /// <summary>What the call carries that a field of its operation is read from (E2.16): its path and query values, its bodies.</summary>
    internal ObservedValues Values(OperationMatch match) =>
        new(new ObservedParameters(Parameters(match)),
            new ObservedBodies(Document(Request.Input.Body), Document(Response.Body)));

    private OrderedDictionary<string, ExampleValue> Parameters(OperationMatch match) =>
        match.Values.WithParameters(Request.Input.QueryParameters());

    private static ObservedDocument Document(ObservedBody? body) =>
        body is null ? ObservedDocument.Empty() : ObservedDocument.Of(body.Value().Json);

    private IEnumerable<ValueNote> Notes() =>
        Response.Body is null ? [new ValueNote(ValuePath.ResponseBody(), Incomplete)] : [];
}
