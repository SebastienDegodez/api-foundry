using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>Each criterion of an API of events at its frontier: what earns its points in an AsyncAPI document, and what almost does.</summary>
public sealed class EventCriteriaTest
{
    private const string Claim = "type: object, properties: { claimId: { type: string } }";

    /// <summary>Two messages more, of which the last one says all but its content.</summary>
    private const string More = """
                $ref: '#/components/messages/QuoteAccepted'
              renewed:
                title: Quote renewed
                summary: A customer renewed a quote.
                traits: [{ $ref: '#/components/messageTraits/followed' }]
                payload: { $ref: '#/components/schemas/Quote' }
                examples: [{ payload: { quoteId: QUO-7 } }]
              withdrawn:
                title: Quote withdrawn
                summary: A customer withdrew a quote.
                traits: [{ $ref: '#/components/messageTraits/followed' }]

        """;

    [Theory]
    [InlineData("2.0.0", 0)]
    [InlineData("2.6.0", 0)]
    [InlineData("3.0.0", 5)]
    [InlineData("3.1.0", 5)]
    public void The_third_version_earns_its_points(string version, int earned) => Assert.Equal(new Points(earned, 5), PointsOf("asyncapi-3", $"asyncapi: {version}"));

    [Theory]
    [InlineData("asyncapi: 1.2.0")]
    [InlineData("asyncapi: 4.0.0")]
    [InlineData("asyncapi: { version: 3.0.0 }")]
    [InlineData("openapi: 3.0.3")]
    [InlineData("asyncapi: 3.0.0\nchannels: {")]
    public void Another_document_is_not_read(string contract) => Assert.Null(ContractScoresModule.Readings().Read(contract, TestContext.Current.CancellationToken)?.Declared as EventContract);

    [Theory]
    [InlineData("{ description: Claims }", true)]
    [InlineData("{ description: ' ' }", false)]
    [InlineData("{ title: Claims, summary: Claims }", false)]
    [InlineData("{ $ref: '#/components/channels/shared' }", true)]
    public void A_channel_is_described_or_not(string channel, bool given) =>
        Assert.Equal(given, Gives("described-channels", $"asyncapi: 3.0.0\nchannels: {{ claims: {channel} }}\ncomponents: {{ channels: {{ shared: {{ description: Shared }} }} }}"));

    [Theory]
    [InlineData("name: Declared, summary: A claim", true)]
    [InlineData("title: Declared, description: A claim", true)]
    [InlineData("name: Declared", false)]
    [InlineData("summary: A claim", false)]
    [InlineData("name: Declared, traits: [{ $ref: '#/components/messageTraits/told' }]", true)]
    public void A_message_is_explained_or_not(string message, bool given) => Assert.Equal(given, Gives("explained-messages", Third(message)));

    [Theory]
    [InlineData("payload: { type: object }", true)]
    [InlineData("payload: {}", false)]
    [InlineData("payload: { $ref: '#/components/schemas/Claim' }", true)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro;version=1.9.0', schema: { type: record } }", true)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro;version=1.9.0', schema: {} }", false)]
    [InlineData("payload: { schemaFormat: 'application/vnd.google.protobuf;version=3', schema: 'message Claim { string id = 1; }' }", true)]
    [InlineData("payload: { schemaFormat: 'application/vnd.google.protobuf;version=3', schema: ' ' }", false)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro', schema: [string, 'null'] }", true)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro', schema: [] }", false)]
    [InlineData("payload: 3", false)]
    [InlineData("name: Declared", false)]
    public void The_content_of_a_message_is_defined_or_not(string message, bool given) => Assert.Equal(given, Gives("defined-contents", Third(message)));

    // A field counts once, where it is declared, in the contents and in the headers.
    [Theory]
    [InlineData("payload: { type: object, properties: { a: { description: Told }, b: { type: string } } }", 1, 3)]
    [InlineData("payload: { type: object, properties: { a: { description: Told } } }, headers: { type: object, properties: { b: {} } }", 1, 3)]
    [InlineData("payload: { type: array, items: { type: object, properties: { a: { description: Told } } } }", 1, 2)]
    [InlineData("payload: { allOf: [{ properties: { a: {} } }], oneOf: [{ properties: { b: {} } }], anyOf: [{ properties: { c: {} } }] }", 0, 4)]
    [InlineData("payload: { type: object, properties: { a: { type: object, description: Told, properties: { b: { description: Told } } } } }", 2, 3)]
    [InlineData("payload: { type: object, additionalProperties: { properties: { a: { description: Told } } }, patternProperties: { x: { properties: { b: {} } } } }", 1, 3)]
    [InlineData("payload: { $defs: { X: { properties: { a: { description: Told } } } }, definitions: { Y: { properties: { b: {} } } } }", 1, 3)]
    [InlineData("payload: { $ref: '#/components/schemas/Claim' }", 0, 1)]
    [InlineData("headers: { $ref: '#/components/schemas/Claim' }, payload: { type: object, properties: { b: {} } }", 0, 2)]
    [InlineData("payload: { type: object, properties: { a: { $ref: '#/components/schemas/Told' } } }", 1, 2)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro', schema: { type: record, fields: [{ name: a, doc: Told, type: string }, { name: b, type: { type: record, fields: [{ name: c, type: ['null', { type: array, items: { type: record, fields: [{ name: d, doc: Told }] } }] }] } }] } }", 2, 5)]
    [InlineData("payload: { schemaFormat: 'application/vnd.google.protobuf', schema: { properties: { a: {} } } }", 0, 1)]
    public void A_field_counts_once_where_it_is_declared(string message, int described, int fields)
    {
        var read = Read(Third(message)).Messages.Fields.All;

        Assert.Equal((described, fields), (read.Count(field => field.Wording.Described), read.Count));
    }

    [Fact]
    public void A_field_is_found_by_its_schema_or_its_message()
    {
        var read = Read(Third("payload: { type: object, properties: { amount: {} } }")).Messages.Fields.All;

        Assert.Equal([new ContractPlace("Claim", "claimId"), new ContractPlace("Shared", "amount")], read.Select(field => field.Wording.Name.Place));
    }

    [Theory]
    [InlineData("payload: { type: integer }, examples: [{ payload: 3 }]", true)]
    [InlineData("payload: { type: integer }, examples: [{ payload: three }]", false)]
    [InlineData("payload: { type: integer }, examples: [{ payload: 3 }, { payload: three }]", false)]
    [InlineData("payload: { type: integer }, examples: [{ headers: { a: 1 } }]", false)]
    [InlineData("payload: { type: integer }", false)]
    [InlineData("payload: { type: integer, examples: [3] }", true)]
    [InlineData("payload: { type: integer, examples: [three] }", false)]
    [InlineData("payload: { type: integer, examples: [three] }, examples: [{ payload: 3 }]", true)]
    [InlineData("examples: [{ payload: 3 }]", false)]
    [InlineData("payload: { $ref: '#/components/schemas/Claim' }, examples: [{ payload: { claimId: C-1 } }]", true)]
    [InlineData("payload: { $ref: '#/components/schemas/Claim' }, examples: [{ payload: { claimId: 1 } }]", false)]
    [InlineData("payload: { schemaFormat: 'application/schema+json;version=draft-07', schema: { type: integer } }, examples: [{ payload: three }]", false)]
    [InlineData("payload: { schemaFormat: 'application/vnd.aai.asyncapi+yaml;version=3.0.0', schema: { type: integer } }, examples: [{ payload: three }]", false)]
    [InlineData("payload: { schemaFormat: 'application/vnd.oai.openapi+yaml;version=3.0.0', schema: { type: integer } }, examples: [{ payload: three }]", false)]
    [InlineData("payload: { schemaFormat: 'application/vnd.apache.avro', schema: { type: int } }, examples: [{ payload: three }]", true)]
    [InlineData("payload: { $ref: '#/components/schemas/Avro' }, examples: [{ payload: three }]", true)]
    [InlineData("payload: { $ref: '#/components/schemas/Written' }, examples: [{ payload: three }]", false)]
    [InlineData("payload: { type: integer }, examples: [{ payload: 3 }], traits: [{ examples: [{ payload: three }] }]", true)]
    [InlineData("payload: { type: integer }, traits: [{ examples: [{ payload: 3 }] }]", true)]
    [InlineData("payload: { type: integer }, traits: [{ examples: [{ payload: three }] }]", false)]
    [InlineData("payload: { type: object, properties: { a: { type: string, nullable: true } } }, examples: [{ payload: { a: null } }]", true)]
    [InlineData("payload: { type: object, properties: { a: { type: string, nullable: false } } }, examples: [{ payload: { a: null } }]", false)]
    [InlineData("payload: { type: array, items: [{ type: integer }, { type: string }], additionalItems: false }, examples: [{ payload: [1, a] }]", true)]
    [InlineData("payload: { type: array, items: [{ type: integer }, { type: string }] }, examples: [{ payload: [a, 1] }]", false)]
    [InlineData("payload: { type: array, items: [{ type: integer }], additionalItems: false }, examples: [{ payload: [1, 2] }]", false)]
    [InlineData("payload: { type: integer, minimum: 1, exclusiveMinimum: true }, examples: [{ payload: 1 }]", false)]
    [InlineData("payload: { type: integer, minimum: 1, exclusiveMinimum: false }, examples: [{ payload: 1 }]", true)]
    [InlineData("payload: { type: integer, maximum: 9, exclusiveMaximum: true }, examples: [{ payload: 9 }]", false)]
    [InlineData("payload: { type: integer, exclusiveMaximum: 9 }, examples: [{ payload: 9 }]", false)]
    [InlineData("payload: { $ref: '#/components/schemas/Pair/items/0' }, examples: [{ payload: 3 }]", true)]
    [InlineData("payload: { allOf: [{ $ref: '#/components/schemas/local-1' }, { $ref: '#/components/schemas/Pair/items/0' }] }, examples: [{ payload: 3 }]", false)]
    public void The_examples_of_a_message_match_its_schema_or_not(string message, bool given) => Assert.Equal(given, Gives(
        "conforming-messages",
        Third(message, "Avro: { schemaFormat: 'application/vnd.apache.avro', schema: { type: int } }\n    Written: { schemaFormat: 'application/schema+json;version=draft-07', schema: { type: integer } }\n    Pair: { items: [{ type: integer }, {}] }\n    local-1: { type: string }")));

    [Theory]
    [InlineData("action: send, summary: Announce", true)]
    [InlineData("action: receive, description: Follow", true)]
    [InlineData("action: publish, summary: Announce", false)]
    [InlineData("summary: Announce", false)]
    [InlineData("action: send", false)]
    [InlineData("action: send, traits: [{ summary: Announce }]", true)]
    public void An_operation_of_the_third_version_is_explained_or_not(string operation, bool given) =>
        Assert.Equal(given, Gives("explained-exchanges", $"asyncapi: 3.0.0\noperations: {{ announce: {{ {operation} }} }}"));

    [Theory]
    [InlineData("subscribe: { summary: Follow }", 5, 5)]
    [InlineData("subscribe: { summary: Follow }, publish: {}", 2, 5)]
    [InlineData("parameters: {}", 0, 5)]
    public void An_operation_of_the_second_version_says_its_way_by_its_place(string channel, int earned, int possible)
    {
        var humans = ScoringGrid.Score(Whole($"asyncapi: 2.6.0\nchannels: {{ claims: {{ {channel} }} }}")).Humans;

        Assert.Equal(new Points(earned, possible), humans.Criteria.Single(points => points.Criterion == "explained-exchanges").Points);
    }

    [Theory]
    [InlineData("3.0.0", "host: 'broker:9092', protocol: kafka", true)]
    [InlineData("3.0.0", "host: 'broker:9092'", false)]
    [InlineData("3.0.0", "protocol: kafka", false)]
    [InlineData("3.0.0", "host: '{region}.broker', protocol: kafka", false)]
    [InlineData("3.0.0", "host: '{region}.broker', protocol: kafka, variables: { region: { default: eu } }", true)]
    [InlineData("3.0.0", "host: '{region}.broker', protocol: kafka, variables: { region: { enum: [eu] } }", false)]
    [InlineData("3.0.0", "host: '{region}.broker', protocol: kafka, variables: { region: { $ref: '#/components/serverVariables/region' } }", true)]
    [InlineData("2.6.0", "url: 'broker:9092', protocol: kafka", true)]
    public void A_server_is_complete_or_not(string version, string server, bool given) =>
        Assert.Equal(given, Gives("complete-broker", $"asyncapi: {version}\nservers: {{ production: {{ {server} }} }}\ncomponents: {{ serverVariables: {{ region: {{ default: eu }} }} }}"));

    [Fact]
    public void One_complete_server_is_enough_and_none_earns_nothing()
    {
        Assert.True(Gives("complete-broker", "asyncapi: 3.0.0\nservers: { a: { host: x }, b: { host: y, protocol: kafka } }"));
        Assert.Equal(new Points(0, 5), PointsOf("complete-broker", "asyncapi: 3.0.0"));
    }

    [Theory]
    [InlineData("contentType: application/json", "", true)]
    [InlineData("name: a", "defaultContentType: application/json", true)]
    [InlineData("name: a", "", false)]
    public void The_format_of_the_content_is_told_or_not(string message, string document, bool given) => Assert.Equal(given, Gives("content-format", Third(message) + "\n" + document));

    [Theory]
    [InlineData("servers: { a: { bindings: { kafka: { schemaRegistryUrl: x } } } }", true)]
    [InlineData("channels: { a: { bindings: { amqp: { is: queue } } } }", true)]
    [InlineData("operations: { a: { bindings: { mqtt: { qos: 1 } } } }", true)]
    [InlineData("channels: { a: { messages: { b: { bindings: { kafka: { key: { type: string } } } } } } }", true)]
    [InlineData("channels: { a: { bindings: { $ref: '#/components/channelBindings/queue' } } }\ncomponents: { channelBindings: { queue: { amqp: { is: queue } } } }", true)]
    [InlineData("channels: { a: { bindings: { kafka: { bindingVersion: 0.5.0 } } } }", false)]
    [InlineData("channels: { a: { bindings: { kafka: {} } } }", false)]
    [InlineData("channels: { a: {} }", false)]
    public void The_settings_of_the_protocol_are_given_or_not(string document, bool given) => Assert.Equal(given, Gives("protocol-settings", "asyncapi: 3.0.0\n" + document));

    [Theory]
    [InlineData("correlationId: { location: '$message.header#/trace' }", true)]
    [InlineData("correlationId: { $ref: '#/components/correlationIds/trace' }", true)]
    [InlineData("correlationId: { description: The request }", false)]
    [InlineData("name: a", false)]
    public void A_message_can_be_followed_or_not(string message, bool given) => Assert.Equal(given, Gives("followed-messages", Third(message)));

    [Theory]
    [InlineData("headers: { properties: { event-id: {} } }", true)]
    [InlineData("headers: { properties: { ce_id: {} } }", true)]
    [InlineData("headers: { properties: { X-Message-Id: {} } }", true)]
    [InlineData("headers: { properties: { Idempotency-Key: {} } }", true)]
    [InlineData("headers: { allOf: [{ $ref: '#/components/schemas/Identified' }] }", true)]
    [InlineData("headers: { $ref: '#/components/schemas/Identified' }", true)]
    [InlineData("headers: { schemaFormat: 'application/schema+json;version=draft-07', schema: { $ref: '#/components/schemas/Identified' } }", true)]
    [InlineData("payload: { allOf: [{ properties: { id: {} } }, { allOf: [{ properties: { source: {} } }, { properties: { specversion: {} } }] }] }", true)]
    [InlineData("headers: { properties: { claimId: {} } }", false)]
    [InlineData("payload: { properties: { id: {} } }", false)]
    [InlineData("payload: { properties: { id: {}, source: {}, specversion: {} } }", true)]
    [InlineData("payload: { properties: { id: {}, source: {} } }", false)]
    [InlineData("traits: [{ headers: { properties: { event-id: {} } } }]", true)]
    public void A_duplicate_is_recognised_or_not(string message, bool given) => Assert.Equal(given, Gives("recognised-duplicates", Third(message, "Identified: { type: object, properties: { message_id: {} } }")));

    [Theory]
    [InlineData("3.0.0", "security: [{ $ref: '#/components/securitySchemes/desk' }]", "", true)]
    [InlineData("3.0.0", "security: [{ type: plain }]", "", true)]
    [InlineData("3.0.0", "security: [{ $ref: '#/components/securitySchemes/nobody' }]", "", false)]
    [InlineData("3.0.0", "security: []", "", true)]
    [InlineData("3.0.0", "protocol: kafka", "", false)]
    [InlineData("3.0.0", "protocol: kafka", "operations: { a: { security: [{ type: plain }] } }", true)]
    [InlineData("3.0.0", "protocol: kafka", "operations: { a: { security: [{ type: plain }] }, b: {} }", false)]
    [InlineData("2.6.0", "security: [{ desk: [] }]", "", true)]
    [InlineData("2.6.0", "security: [{ nobody: [] }]", "", false)]
    [InlineData("2.6.0", "security: [{ desk: [], nobody: [] }]", "", false)]
    [InlineData("2.6.0", "security: [desk]", "", false)]
    [InlineData("2.6.0", "security: ['null']", "", false)]
    [InlineData("3.0.0", "protocol: kafka", "operations: { a: { security: [{ type: plain }] }, b: { $ref: '#/nowhere' } }", false)]
    public void The_access_to_a_server_is_declared_or_not(string version, string server, string document, bool given) => Assert.Equal(
        given,
        Gives("broker-access", $"asyncapi: {version}\nservers: {{ production: {{ {server} }} }}\ncomponents: {{ securitySchemes: {{ desk: {{ type: plain }} }} }}\n{document}"));

    [Theory]
    [InlineData("host: broker, protocol: kafka-secure", true)]
    [InlineData("host: broker, protocol: AMQPS", true)]
    [InlineData("host: broker, protocol: kafka", false)]
    [InlineData("host: broker, protocol: ws", false)]
    [InlineData("host: 'localhost:9092', protocol: kafka", true)]
    [InlineData("host: localhost, protocol: kafka", true)]
    [InlineData("host: localhost.example.test, protocol: kafka", false)]
    [InlineData("host: '127.0.0.1/claims', protocol: mqtt", true)]
    [InlineData("url: 'amqps://broker', protocol: rabbit", true)]
    [InlineData("url: 'amqp://broker', protocol: rabbit", false)]
    [InlineData("url: 'mqtt://localhost:1883', protocol: mqtt", true)]
    [InlineData("host: broker, protocol: nats", null)]
    [InlineData("host: broker", null)]
    public void A_server_is_encrypted_or_not_or_does_not_say(string server, bool? given)
    {
        var points = PointsOf("encrypted-broker", $"asyncapi: 3.0.0\nservers: {{ production: {{ {server} }} }}");

        Assert.Equal(given, points is null ? null : points.Earned == points.Possible);
    }

    [Theory]
    [InlineData("event-contact", "contact: { email: a@example.test }", true)]
    [InlineData("event-contact", "contact: { url: 'https://a.example.test' }", true)]
    [InlineData("event-contact", "contact: { name: Claims team }", false)]
    [InlineData("event-licence", "license: { name: MIT }", true)]
    [InlineData("event-licence", "termsOfService: 'https://a.example.test'", true)]
    [InlineData("event-licence", "license: {}", false)]
    public void Someone_to_ask_and_a_licence_are_given_or_not(string criterion, string info, bool given) =>
        Assert.Equal(given, Gives(criterion, $"asyncapi: 3.0.0\ninfo: {{ {info} }}"));

    [Theory]
    [InlineData("payload: { $ref: '#/components/schemas/Nowhere' }", true)]
    [InlineData("payload: { type: object, properties: { $ref: { type: string } } }", false)]
    [InlineData("payload: { type: object }, examples: [{ payload: { $ref: '#/nowhere' } }]", false)]
    [InlineData("payload: { $ref: '#/components/schemas/Claim' }", false)]
    [InlineData("payload: { type: object, properties: { default: { $ref: '#/components/schemas/Nowhere' } } }", true)]
    [InlineData("payload: { type: object, definitions: { example: { $ref: '#/components/schemas/Nowhere' } } }", true)]
    [InlineData("payload: { type: object, default: { $ref: '#/nowhere' } }", false)]
    public void A_reference_to_nothing_is_told_the_data_aside(string message, bool broken) => Assert.Equal(broken, Whole(Third(message)).HasBrokenReference);

    [Theory]
    [InlineData("payload: { $ref: './claim.yaml' }", "./claim.yaml")]
    [InlineData("payload: { properties: { $ref: './claim.yaml' } }", "./claim.yaml")]
    [InlineData("payload: { $ref: 'https://a.example.test/claim.yaml#/Claim' }", "https://a.example.test/claim.yaml#/Claim")]
    public void A_contract_that_refers_to_another_document_is_not_read_and_says_which(string message, string reference)
    {
        var readings = ContractScoresModule.Readings();

        Assert.Null(readings.Read(Third(message), TestContext.Current.CancellationToken));
        Assert.Equal(reference, readings.Flaw(Third(message)).Reference);
    }

    // The status: clear, "Basic" at best; a message without content, "Ready" at best for the agents; a reference to nothing, "Not ready".
    [Theory]
    [InlineData("protocol: kafka-secure", "protocol: kafka", "encrypted-broker", ReadinessLevel.Basic, ReadinessLevel.Basic)]
    [InlineData("        $ref: '#/components/messages/QuoteAccepted'\n", More, "defined-contents", ReadinessLevel.Ready, ReadinessLevel.Ready)]
    [InlineData("payload: { $ref: '#/components/schemas/Quote' }", "payload: { $ref: '#/components/schemas/Nowhere' }", "broken-reference", ReadinessLevel.NotReady, ReadinessLevel.NotReady)]
    public void The_limits_of_the_status_apply_with_their_reason(string before, string after, string reason, ReadinessLevel agents, ReadinessLevel humans)
    {
        var whole = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference", "quotes-events-1.0.yaml"));
        Assert.Contains(before, whole, StringComparison.Ordinal);

        var score = ScoringGrid.Score(Whole(whole.Replace(before, after, StringComparison.Ordinal)));

        Assert.Equal((agents, humans), (score.Agents.Readiness.Level, score.Humans.Readiness.Level));
        Assert.Contains(reason, score.Agents.Readiness.Limits);
    }

    [Fact]
    public void A_definition_named_as_a_copy_would_be_keeps_its_rules() => Assert.True(Gives("conforming-messages", Third(
        "payload: { properties: { a: { $ref: '#/$defs/local-1' }, b: { $ref: '#/x-name' } }, $defs: { x: { $ref: '#/x-name' }, local-1: { type: integer } } }, examples: [{ payload: { a: 1, b: Lina } }]")
        + "\nx-name: { type: string }"));

    // What a part is named never hides it, be it the name of a keyword that holds data.
    [Theory]
    [InlineData("channels: { default: { $ref: '#/nowhere' } }")]
    [InlineData("operations: { examples: { $ref: '#/nowhere' } }")]
    [InlineData("components: { messages: { example: { $ref: '#/nowhere' } } }")]
    [InlineData("components: { channelBindings: { default: { $ref: '#/nowhere' } } }")]
    [InlineData("channels: { $ref: '#/nowhere' }")]
    [InlineData("components: { schemas: { $ref: '#/nowhere' } }")]
    [InlineData("components: { $ref: '#/nowhere' }")]
    public void A_part_named_as_a_keyword_is_checked_too(string document) => Assert.True(Whole("asyncapi: 3.0.0\n" + document).HasBrokenReference);

    [Fact]
    public void A_message_that_refers_to_the_whole_document_keeps_the_name_of_its_place()
    {
        var read = Read("asyncapi: 3.0.0\nchannels: { claims: { messages: { declared: { $ref: '#' } } } }");

        Assert.Equal([new ContractPlace("claims")], read.Messages.All.Select(message => message.Place));
    }

    // Two schemas made of one another carry the same fields, whichever is read first.
    [Fact]
    public void Two_schemas_made_of_one_another_identify_their_messages_both() => Assert.Equal(new Points(5, 5), PointsOf("recognised-duplicates", """
        asyncapi: 3.0.0
        channels:
          claims:
            messages:
              a: { headers: { $ref: '#/components/schemas/A' } }
              b: { headers: { $ref: '#/components/schemas/B' } }
        components:
          schemas:
            A: { allOf: [{ $ref: '#/components/schemas/B' }], properties: { event-id: {} } }
            B: { allOf: [{ $ref: '#/components/schemas/A' }] }
        """));

    // The older version says the same otherwise: it loses the points of its version alone.
    [Fact]
    public void The_same_contract_in_the_second_version_loses_the_points_of_the_version_alone()
    {
        var whole = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ContractScores", "reference", "quotes-events-asyncapi-2.yaml"));

        var score = ScoringGrid.Score(Whole(whole));

        Assert.Equal((new Points(92, 97), new Points(74, 79)), (score.Agents.Total(), score.Humans.Total()));
    }

    // A shared message counts once, whoever uses it; one written on the spot is found by its channel.
    [Fact]
    public void A_shared_message_counts_once_and_each_part_is_found()
    {
        var read = Read("""
            asyncapi: 2.6.0
            channels:
              claims/declared:
                publish: { message: { oneOf: [{ $ref: '#/components/messages/Declared' }, { name: Withdrawn }, { summary: Unnamed }] } }
                subscribe: { message: { $ref: '#/components/messages/Declared' } }
            components: { messages: { Declared: {}, Unused: {} } }
            """);

        Assert.Equal(
            [new ContractPlace("Declared"), new ContractPlace("publish claims/declared", "Withdrawn"), new ContractPlace("publish claims/declared")],
            read.Messages.All.Select(message => message.Place));
        Assert.Equal([new ContractPlace("publish claims/declared"), new ContractPlace("subscribe claims/declared")], read.Exchange.Routes.Operations.Select(operation => operation.Place));
        Assert.Equal([new ContractPlace("claims/declared")], read.Exchange.Routes.Channels.Select(channel => channel.Place));
    }

    [Fact]
    public void A_contract_with_anchors_is_read_expanded() => Assert.True(Gives(
        "described-channels", "asyncapi: 3.0.0\nchannels:\n  a: &told { description: Told }\n  b: { <<: *told }"));

    [Fact]
    public void A_schema_of_itself_ends() => Assert.True(Gives(
        "conforming-messages",
        Third("payload: { $ref: '#/components/schemas/Node' }, examples: [{ payload: { next: { next: {} } } }]", "Node: { type: object, properties: { next: { $ref: '#/components/schemas/Node' } } }")));

    /// <summary>A contract of one shared message, in the third version.</summary>
    private static string Third(string message, string schemas = "Told: { type: string, description: Told }") => $$"""
        asyncapi: 3.0.0
        channels: { claims: { messages: { declared: { $ref: '#/components/messages/Shared' } } } }
        components:
          messages: { Shared: { {{message}} } }
          messageTraits: { told: { summary: Told by a trait } }
          correlationIds: { trace: { location: '$message.header#/trace' } }
          schemas:
            Claim: { {{Claim}} }
            {{schemas}}
        """;

    private static ContractToScore Whole(string contract) => Assert.IsType<ContractToScore>(ContractScoresModule.Readings().Read(contract, TestContext.Current.CancellationToken));

    private static EventContract Read(string contract) => Assert.IsType<EventContract>(Whole(contract).Declared);

    private static bool Gives(string criterion, string contract) => PointsOf(criterion, contract) is { } points && points.Earned == points.Possible;

    /// <summary>The points on this criterion, for the agents or else for the humans; none when it has nothing to judge.</summary>
    private static Points? PointsOf(string criterion, string contract)
    {
        var score = ScoringGrid.Score(Whole(contract));
        return score.Agents.Criteria.Concat(score.Humans.Criteria).FirstOrDefault(points => points.Criterion == criterion)?.Points;
    }
}
