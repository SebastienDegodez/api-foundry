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

    /// <summary>The type of its answer, its lists left aside.</summary>
    internal string Answered(AnswerTypes types) => types.OfField(Query.Called.Root(), Query.Called.Name())!;

    /// <summary>Whether the schema allows what a client asked of it, whatever was answered.</summary>
    internal bool Allows(SelectedField asked, AnswerTypes types) => Query.Called.Declares(asked.Field.Called.Arguments) && asked.Fits(Answered(types), types);

    /// <summary>How many places of its answer a client asked for.</summary>
    internal int Places(SelectedField asked, AnswerTypes types) => AskedPlaces.Of(Answered(types), asked.Within, types).Count();

    /// <summary>
    /// What a client asked and was answered, as a call to count in its case (E2.3, E2.16): the arguments read as the body of a request, the
    /// answer as the body of its response, under the names of the schema.
    /// </summary>
    internal CallReading<CountedCall> Read(SelectedField asked, AnswerTypes types, FieldAnswer answered)
    {
        var type = Answered(types);
        if (AnswerReader.IsTooLarge(asked.Within, answered.Value))
        {
            return UnreadReason.TooLarge;
        }

        if (new AnswerReader(types).Read(type, asked.Within, answered.Value) is not { } answer)
        {
            return UnreadReason.UnknownType;
        }

        var sent = Query with { Asked = Query.Asked with { Selection = new SelectionWriter(types).Written(type, asked.Within, answered.Value) } };
        var arguments = Query.Called.Given(asked.Field.Called.Arguments);
        var body = Query.Asked.Named ? new ExampleValue("{" + JsonText.Quoted(Query.Called.Name()) + ":" + answer.Value!.Json + "}") : answer.Value!;
        var reading = new ContractOperation(Key, Exchanged).ObservedFields(Success)
            .Asking(field => !field.IsInResponse() || answer.Holds(AnswerPlaceKind.Missing, field.Path()))
            .Read(Key, new ResponseShape(Success, Json), new ObservedValues(new ObservedParameters(None), new ObservedBodies(ObservedDocument.Of(arguments.Json), ObservedDocument.Of(body.Json))));
        var places = AskedPlaces.Of(type, asked.Within, types);
        ValueTraces noted = Noted(reading, answer, places.Lacking(type, types), answered);
        return new CountedCall(
            new AskedReading(reading, Told(reading, answer, Query.Asked.Named ? AskedPlaces.Only(Query.Called.Name()) : places).Answered(answered.Outcome.Errors)),
            new ToldCall(ComparedArguments.Of(Key, arguments), name => new FirstCall(new Example(new ExampleKey(Key, name), ExampleLabel.Of(Technique.Traffic),
                new ExampleExchange(new ExampleRequest(new ExampleParameters(None), arguments), new ExampleResponse(Success, new Payload(Json, body))), noted), new SentCall(sent, example => answered.Outcome.Errors?.Told(example, asked) ?? example))));
    }

    /// <summary>What the call tells of its case: the arguments, and the fields it asked.</summary>
    private static AskedPartitions Told(CaseReading reading, ReadAnswer answer, AskedPlaces places) => new([.. reading.Readings.All.Select(read =>
        !read.Field.IsInResponse() || places.Holds(read.Field.Field.Path)
            ? new AskedPartition(read.Partition(), read.IsOutside() && !answer.Holds(AnswerPlaceKind.OfSeveralTypes, read.Field.Path()))
            : null)]);

    /// <summary>
    /// What the review says of the call: a field of a type among several is not judged, the design describing one of them alone; of an answer with errors,
    /// not what it did not ask, and nothing of a value the errors took the place of.
    /// </summary>
    private static ValueTraces Noted(CaseReading reading, ReadAnswer answer, IEnumerable<FieldPath> lacking, FieldAnswer answered) => new([],
        [.. reading.Outside().Notes.Where(note => !answer.Holds(AnswerPlaceKind.OfSeveralTypes, note.Path) && !(answered.IsRefused() && note.Path.IsWithin(ValuePath.ResponseBody()))),
            .. answer.At(AnswerPlaceKind.WithArguments).Select(path => new ValueNote(path, ValueNote.FieldWithArgumentsLeftOut)),
            .. answered.Outcome.Errors is null ? lacking.Select(field => field.InResponseBody()).Except(answer.At(AnswerPlaceKind.WithArguments)).Select(path => new ValueNote(path, ValueNote.FieldsNotAsked)) : [],
            .. answered.Outcome.IsServed ? Array.Empty<ValueNote>() : [new ValueNote(ValuePath.ResponseStatus(), ValueNote.StatusNotServed)]]);
}
