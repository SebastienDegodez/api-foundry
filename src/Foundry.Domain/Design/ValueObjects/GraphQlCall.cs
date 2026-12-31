using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A query or a mutation examples are designed for: its arguments are the body of a request, its answer the body of the response.
/// The techniques run on it as on a REST operation; what they design is then told as GraphQL sends it: the query and its
/// variables, and the answer under <c>data</c>, whole (<see cref="WholeAnswer"/>).
/// </summary>
public sealed record GraphQlCall(GraphQlQuery Query, OperationSpecification Exchanged) : IGraphQlCall
{
    private const string Success = "200";

    private static readonly MediaType Json = new("application/json");

    private static readonly Dictionary<string, ExampleValue> None = [];

    public OperationKey Key => Query.Called.Key;

    public bool IsChosenByArguments => Query.Called.IsCompared();

    public IEnumerable<string> FieldNames() => Exchanged.FieldNames();

    /// <summary>What the techniques design for the call, but the examples whose answer Microcks would evaluate instead of giving it; each is reported.</summary>
    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designed = techniques(new ContractOperation(Key, Exchanged));
        var examples = designed.Examples.Stream().ToLookup(IsEvaluated);
        return new ExampleDesign(
            new ExampleSet([.. examples[false].Select(Told)]),
            [.. designed.Gaps().Select(Told), .. examples[true].Select(Left).Distinct()],
            []);
    }

    private static bool IsEvaluated(Example example) => example.Response().Payload?.Body is { } answer && GraphQlAnswering.IsEvaluated(answer.Json);

    private CoverageGap Left(Example example) => new(Key, string.Empty, example.Label(), GapReason.AnswerReadByMicrocks);

    private static CoverageGap Told(CoverageGap gap) =>
        gap.Reason() == GapReason.NoErrorResponse ? new CoverageGap(gap.Operation(), gap.Field(), gap.Label(), GapReason.InvalidNotAnswered) : gap;

    private Example Told(Example example)
    {
        var whole = new WholeAnswer();
        var answer = whole.Of(Exchanged.Responses.Nominal()!.Content()!.Body.Schema!, example.Response().Payload!.Body!);
        return Query.Told(new Example(example.Key(), example.Label(),
            new ExampleExchange(example.Request(), example.Response() with { Payload = new Payload(Json, answer) }), whole.Traced(example.Values())));
    }

    /// <summary>
    /// Counts what a client asked and was answered in its case (E2.3, E2.16): the arguments read as the body of a request, the answer
    /// as the body of its response, with the fields asked alone. Nothing for a call that does not fit the schema.
    /// </summary>
    internal void Observe(AskedGraphQl asked, GraphQlRequest request, ObservedCases cases)
    {
        if (request.Answer(Query.Called.Name()) is not { } answered || !Query.Called.Declares(asked.Call.Arguments) || Query.Asked.Named != (asked.Fields.Fields.Count == 0))
        {
            return;
        }

        var sent = Query with { Asked = Query.Asked with { Selection = new GraphQlSelection(asked.Fields.Text(), string.Empty) } };
        var arguments = Arguments(asked, request);
        var answer = Query.Asked.Named ? new ExampleValue("{" + JsonText.Quoted(Query.Called.Name()) + ":" + answered.Json + "}") : asked.Fields.Of(answered);
        var reading = new ContractOperation(Key, Exchanged).ObservedFields(Success)
            .Asking(field => !field.IsInResponse() || Query.Asked.Named || asked.Fields.Asks(field.Field.Path))
            .Read(Key, new ResponseShape(Success, Json), new ObservedValues(new ObservedParameters(None), new ObservedBodies(ObservedDocument.Of(arguments.Json), Document(answer))));
        cases.Count(reading, name => new FirstCall(new Example(new ExampleKey(Key, name), ExampleLabel.Of(Technique.Traffic),
            new ExampleExchange(new ExampleRequest(new ExampleParameters(None), arguments), new ExampleResponse(Success, new Payload(Json, answer))), reading.Outside()), sent));
    }

    /// <summary>The arguments the call gives, by their name in the schema.</summary>
    private static ExampleValue Arguments(AskedGraphQl asked, GraphQlRequest request) => new("{" + string.Join(',', asked.Call.Arguments
        .Select(argument => (argument.Name, Value: request.Variable(argument.Variable))).Where(argument => argument.Value is not null)
        .Select(argument => JsonText.Quoted(argument.Name) + ":" + argument.Value!.Json)) + "}");

    /// <summary>An object that is not found is <c>null</c>: it lacks none of its fields.</summary>
    private static ObservedDocument Document(ExampleValue answer) => answer.Json == "null" ? ObservedDocument.Empty() : ObservedDocument.Of(answer.Json);
}
