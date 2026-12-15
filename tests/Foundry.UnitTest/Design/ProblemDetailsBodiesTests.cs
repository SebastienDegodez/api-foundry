using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The cases of the Problem Details error bodies (#625) that problem-details-errors.feature does not reach: what the
/// contract gives an error body (an example, a schema that refuses an object), a status without reason phrase, an
/// <c>application/problem+json</c> schema with properties of its own, several media types without it, and the path of
/// the request as the instance.
/// </summary>
public sealed class ProblemDetailsBodiesTests
{
    private static readonly OperationKey ReadPastry = new("GET /pastry/{name}");
    private static readonly MediaType Json = new("application/json");
    private static readonly MediaType Xml = new("application/xml");
    private static readonly MediaType ProblemJson = new("application/problem+json");
    private static readonly ValueResolution Resolution = ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete,
        ValueLanguage.French, new SeededDrawSource());

    private const string NotFound =
        """{"type":"about:blank","title":"Not Found","status":404,"detail":"Not Found : /pastry/unknown-name-404","instance":"/pastry/unknown-name-404"}""";

    [Fact]
    public void AStatusWithoutReasonPhraseStaysWithoutBody()
    {
        var operation = Operation(new ResponseSpecification("200", null, []));

        Assert.Null(operation.NominalExample(Resolution)!.Response().Payload);
    }

    [Fact]
    public void AnErrorBodyTheContractGivesByExampleIsKept()
    {
        var examples = new DeclaredExamples(new Dictionary<string, ExampleValue> { ["gone"] = new("""{"message":"gone"}""") });

        var response = Error("404", new DeclaredContent(Json, new BodySpecification(null, examples)), [Json]);

        Assert.Equal("""{"message":"gone"}""", response.Payload!.Body!.Json);
    }

    [Fact]
    public void AFreeObjectThatDeclaresAnExampleKeepsIt()
    {
        var schema = new SchemaSpecification(
            new DeclaredValues(new ExampleValue("""{"reason":"sold out"}"""), EnumeratedValues.None()),
            new SchemaStructure(SchemaType.Of("object"), SchemaMembers.None()));

        var response = Error("404", Content(Json, schema), [Json]);

        Assert.Equal("""{"reason":"sold out"}""", response.Payload!.Body!.Json);
    }

    [Fact]
    public void ASchemaThatRefusesAnObjectKeepsTheBodyItResolvesTo()
    {
        var response = Error("404", Content(Json, Object("string", Properties.None())), [Json]);

        Assert.Equal((Json, (ExampleValue?)null), (response.Payload!.MediaType, response.Payload.Body));
    }

    [Fact]
    public void AProblemJsonSchemaWithPropertiesOfItsOwnAnswersTheProblemDetails()
    {
        var properties = new Properties(new Dictionary<string, SchemaSpecification> { ["title"] = Object("string", Properties.None()) });

        var response = Error("404", Content(ProblemJson, Object("object", properties)), [ProblemJson]);

        Assert.Equal((ProblemJson, NotFound), (response.Payload!.MediaType, response.Payload.Body!.Json));
    }

    [Fact]
    public void SeveralMediaTypesWithoutProblemJsonAnswerAndAskProblemJson()
    {
        var exchange = Exchange(new ResponseSpecification("404", Content(Json, null), [Json, Xml]));

        Assert.Equal((ProblemJson, "application/problem+json"), (exchange.Response.Payload!.MediaType, Accept(exchange.Request)));
    }

    [Fact]
    public void TheInstanceIsThePathOfTheRequestEachValueEscapedAsASegment()
    {
        var request = new ExampleRequest(new ExampleParameters(new Dictionary<string, ExampleValue> { ["name"] = ExampleValueOf("Eclair Cafe/2") }), null);

        Assert.Equal("/pastry/Eclair%20Cafe%2F2", request.Path(ReadPastry));
    }

    private static ExampleValue ExampleValueOf(string text) => new("\"" + text + "\"");

    private static ExampleResponse Error(string status, DeclaredContent? content, ValueList<MediaType> mediaTypes) =>
        Exchange(new ResponseSpecification(status, content, mediaTypes)).Response;

    private static ExampleExchange Exchange(ResponseSpecification response) =>
        Assert.Single(Operation(response).ErrorDesign(Resolution).Examples.Stream()).Exchange();

    private static ContractOperation Operation(ResponseSpecification response)
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification> { ["name"] = Object("string", Properties.None()) };
        return new ContractOperation(ReadPastry, new OperationSpecification(
            new RequestSpecification(new ParameterSpecifications(parameters), (SchemaSpecification?)null),
            new ResponseSpecifications([response])));
    }

    private static string? Accept(ExampleRequest request)
    {
        string? accept = null;
        request.Parameters.ForEachHeader((name, value) => accept = name == "Accept" ? value : accept);
        return accept;
    }

    private static DeclaredContent Content(MediaType mediaType, SchemaSpecification? schema) =>
        new(mediaType, new BodySpecification(schema, DeclaredExamples.None()));

    private static SchemaSpecification Object(string type, Properties properties) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), new SchemaMembers(properties, null)));
}
