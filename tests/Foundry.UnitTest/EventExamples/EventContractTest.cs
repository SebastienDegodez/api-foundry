using System.Text.Json.Nodes;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.EventExamples;

/// <summary>What a contract of events answers the generation, and the written form of what is said of its messages.</summary>
public sealed class EventContractTest
{
    private static readonly OperationKey Created = new("SUBSCRIBE orders/created");

    [Fact]
    public void The_nominal_and_the_bounds_are_designed_when_no_technique_is_asked()
    {
        Assert.Equal([Technique.Nominal, Technique.BoundaryValues], Contract().Selected([]));
        Assert.Equal([Technique.EquivalencePartitions], Contract().Selected([Technique.EquivalencePartitions]));
    }

    [Fact]
    public void A_technique_for_calls_is_refused_even_beside_one_that_suits() =>
        Assert.All(
            [Technique.DeclaredError, Technique.ConstraintNegative, Technique.Gherkin, Technique.Traffic, Technique.StateTransitions, Technique.Arazzo],
            technique => Assert.Equal(technique.Text, Assert.Throws<TechniqueNotForEventsException>(() => Contract().Selected([Technique.Nominal, technique])).Technique));

    [Fact]
    public void Nothing_answers_a_message_and_a_message_without_example_has_no_field()
    {
        Assert.Empty(Contract().DeclaredStatuses(Created));
        Assert.Empty(Contract().FieldNames());
        Assert.Equal((ContractKind.Events, 1), (Contract().Kind, Contract().OperationKeys().Count));
    }

    [Fact]
    public void An_api_of_events_has_at_least_one_message() =>
        Assert.Throws<ContractWithoutOperationException>(() => new EventMessages([]));

    [Fact]
    public async Task Of_two_messages_that_give_examples_of_one_name_the_first_is_kept()
    {
        var carried = (await new OpenApiContractReader().ReadAsync(Call, TestContext.Current.CancellationToken)).RequestOf(new OperationKey("POST /a"));
        var message = new EventMessage(new MessageKey(Created, "M"), carried!);

        var design = new ExampleDesigner([new NominalExampleDesigner()]).Design(new EventContract(Api, new EventMessages([message, message])), Resolution());

        Assert.Equal(["M nominal"], design.Examples.Stream().Select(example => example.Name()));
    }

    [Theory]
    [InlineData(GapReason.NoConstraint, "no-constraint")]
    [InlineData(GapReason.NoErrorResponse, "no-error-response")]
    [InlineData(GapReason.InvalidNotSent, "invalid-not-sent")]
    [InlineData(GapReason.ChannelParameters, "channel-parameters")]
    [InlineData(GapReason.ExpectsReply, "expects-reply")]
    [InlineData(GapReason.ContentElsewhere, "content-elsewhere")]
    [InlineData(GapReason.ContentNotJson, "content-not-json")]
    [InlineData(GapReason.ContentNotDescribed, "content-not-described")]
    [InlineData(GapReason.ReadByMicrocks, "read-by-microcks")]
    [InlineData(GapReason.HeaderSplit, "header-split")]
    [InlineData(GapReason.TooManyExamples, "too-many-examples")]
    public void Every_reason_has_its_code(GapReason reason, string code) => Assert.Equal(code, reason.Text());

    [Theory]
    [InlineData("{\"a\": 1}", "{\"a\":1}")]
    [InlineData("\"42\"", "42")]
    [InlineData("\"plain text\"", "\"plain text\"")]
    [InlineData("7", "7")]
    public void The_text_of_a_content_is_read_as_the_json_it_writes(string written, string read) =>
        Assert.Equal(read, MessagePayload.Read(JsonNode.Parse(written))!.ToJsonString());

    private static readonly ContractDocument Call = new("a.yaml", """
        openapi: 3.1.0
        info: {title: A, version: '1'}
        paths:
          /a:
            post:
              requestBody: {content: {application/json: {schema: {type: object, required: [id], properties: {id: {type: integer, example: 7}}}}}}
              responses: {'200': {description: ok}}
        """);

    private static readonly ApiIdentity Api = ApiIdentity.Of("orders-events", "1.0.0");

    private static EventContract Contract() =>
        new(Api, new EventMessages([new UnsentMessage(new MessageKey(Created, "OrderCreated"), GapReason.ContentNotJson)]));

    private static ValueResolution Resolution() =>
        ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.Of("fr"), new SeededDrawSource());
}
