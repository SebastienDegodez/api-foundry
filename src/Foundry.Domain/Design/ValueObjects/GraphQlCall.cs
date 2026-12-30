using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A query or a mutation examples are designed for: its arguments are the body of a request, its answer the body of the response.
/// The techniques run on it as on a REST operation; what they design is then told as GraphQL sends it: the query and its
/// variables, and the answer under <c>data</c>, whole (<see cref="WholeAnswer"/>).
/// </summary>
public sealed record GraphQlCall(GraphQlQuery Query, OperationSpecification Exchanged) : IGraphQlCall
{
    private static readonly MediaType Json = new("application/json");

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
        return new Example(example.Key(), example.Label(),
            new ExampleExchange(Sent(example.Request()), example.Response() with { Payload = new Payload(Json, Query.Data(answer)) }),
            whole.Traced(example.Values()).OfGraphQl(Query));
    }

    private ExampleRequest Sent(ExampleRequest request)
    {
        var variables = request.Body is { } body ? JsonText.Members(body)! : [];
        var text = Query.Text(variables.Keys.ToHashSet());
        var members = "\"query\":" + JsonText.Quoted(text) + (variables.Count == 0 ? string.Empty : ",\"variables\":" + request.Body!.Json);
        return request with { Body = new ExampleValue("{" + members + "}") };
    }
}
