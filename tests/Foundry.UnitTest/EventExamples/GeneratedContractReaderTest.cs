using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.EventExamples;

/// <summary>What the messages of an AsyncAPI contract, as teams and strangers write them, are designed from.</summary>
public sealed class GeneratedContractReaderTest
{
    private const string Anything = "payload: {type: object, required: [id], properties: {id: {type: integer, example: 7}}}";

    private static readonly GeneratedContractReader Reader = new(new OpenApiContractReader());

    [Fact]
    public async Task An_openapi_contract_is_read_as_a_rest_one()
    {
        var read = await Reader.ExampleContractAsync(new ContractDocument("a.yaml", "openapi: 3.1.0\ninfo: {title: A, version: '1'}\npaths: {/a: {get: {responses: {'200': {description: ok}}}}}"), Token);

        Assert.Equal((ContractKind.Rest, "GET /a", ["200"]), (read.Kind, read.OperationKeys().Single().Value, read.DeclaredStatuses(new OperationKey("GET /a"))));
        Assert.Equal([Technique.Nominal, Technique.DeclaredError], read.Selected([]));
    }

    [Fact]
    public async Task Whoever_needs_calls_is_refused_a_contract_of_events() =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await Reader.ReadAsync(OrdersEvents.Second(), Token));

    [Theory]
    [InlineData("asyncapi: 2.6.0\nchannels: {a: {subscribe: {message: {payload: {type: object}}}}}")]
    [InlineData("asyncapi: 2.6.0\ninfo: {title: A}\nchannels: {a: {subscribe: {message: {payload: {type: object}}}}}")]
    [InlineData("asyncapi: 1.2.0\ninfo: {title: A, version: '1'}\ntopics: {}")]
    [InlineData("asyncapi: [")]
    public async Task A_document_that_names_no_api_or_follows_no_known_version_is_refused(string text) =>
        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await Reader.ExampleContractAsync(new ContractDocument("a.yaml", text), Token));

    [Fact]
    public async Task A_contract_without_operation_is_refused() =>
        await Assert.ThrowsAsync<ContractWithoutOperationException>(async () => await ReadAsync("channels: {a: {description: no operation}}"));

    [Fact]
    public async Task A_message_is_named_by_itself_else_by_the_reference_to_it_and_two_of_one_name_by_their_rank() =>
        Assert.Equal(["Own nominal", "Shared nominal", "Own #2 nominal", "nominal", "#2 nominal"], await NamesAsync($$"""
            channels:
              a:
                subscribe:
                  message:
                    oneOf:
                      - {name: Own, {{Anything}}}
                      - {$ref: '#/components/messages/Shared'}
                      - {name: Own, {{Anything}}}
                      - { {{Anything}} }
                      - { {{Anything}} }
            components: {messages: {Shared: { {{Anything}} } } }
            """));

    [Fact]
    public async Task An_endless_name_is_cut() =>
        Assert.Equal([new string('n', 100) + " nominal"], await NamesAsync(Subscribe($"name: {new string('n', 300)}, {Anything}")));

    [Fact]
    public async Task A_name_is_never_cut_inside_a_character() =>
        Assert.Equal([new string('n', 99) + " nominal"], await NamesAsync(Subscribe($"name: {new string('n', 99)}😀😀, {Anything}")));

    [Fact]
    public async Task The_headers_OpenAPI_ignores_are_those_of_a_message_as_any_other()
    {
        const string Headers = "headers: {type: object, required: [Content-Type, Accept, Authorization], properties: {Content-Type: {type: string, example: application/json}, Accept: {type: string, example: request.a}, Authorization: {type: string, example: none}}}";

        var design = Nominal(await ReadAsync(Subscribe("name: M, " + Headers + ", " + Anything)));

        Assert.Equal(["eventMessage.headers.Content-Type", "eventMessage.headers.Accept", "eventMessage.headers.Authorization", "eventMessage.payload.id"],
            design.Examples.Stream().Single().Values().Values.Select(trace => trace.Path.Text));
    }

    [Fact]
    public async Task In_the_third_version_a_message_is_named_by_its_place_in_its_channel() =>
        Assert.Equal(["Placed nominal"], await NamesAsync($$"""
            channels: {c: {address: a, messages: {Placed: { {{Anything}} } } } }
            operations: {say: {action: send, channel: {$ref: '#/channels/c'} } }
            """, "3.0.0"));

    [Theory]
    [InlineData("a/{id}", "name: M, " + Anything, "channel-parameters")]
    [InlineData("a", "name: M, contentType: application/xml, " + Anything, "content-not-json")]
    [InlineData("a", "name: M, schemaFormat: 'application/vnd.google.protobuf;version=3', payload: 'syntax = proto3;'", "content-not-json")]
    [InlineData("a", "name: M, payload: {schemaFormat: 'application/vnd.apache.avro;version=1.9.0', schema: {type: record}}", "content-not-json")]
    [InlineData("a", "name: M, payload: {type: object, properties: {x: {schemaFormat: 'application/vnd.apache.avro;version=1.9.0', schema: {type: record}}}}", "content-not-json")]
    [InlineData("a", "name: M, payload: {}", "content-not-described")]
    [InlineData("a", "name: M", "content-not-described")]
    [InlineData("a", "name: M, payload: {$ref: 'https://elsewhere.test/m.json'}", "content-elsewhere")]
    [InlineData("a", "name: M, payload: {$ref: '#/components/schemas/Absent'}", "content-elsewhere")]
    [InlineData("a", "name: M, payload: {type: object, properties: {x: {allOf: [{$ref: './x.json'}]}}}", "content-elsewhere")]
    [InlineData("a", "name: M, traits: [{$ref: './trait.yaml'}], " + Anything, "content-elsewhere")]
    [InlineData("a", "name: M, headers: {type: object, properties: {h: {$ref: './x.json'}}}, " + Anything, "content-elsewhere")]
    [InlineData("a", "name: M, payload: {type: object, required: [x], properties: {x: {type: string, example: 'response.code'}}}", "read-by-microcks")]
    [InlineData("a", "name: M, headers: {type: object, required: [h], properties: {h: {type: string, example: '{{ uuid() }}'}}}, " + Anything, "read-by-microcks")]
    [InlineData("a", "name: M, headers: {type: object, required: [h], properties: {h: {type: string, example: 'a,b'}}}, " + Anything, "header-split")]
    public async Task A_message_the_mock_would_not_send_or_the_contract_does_not_tell_has_no_example_and_says_why(string channel, string message, string reason)
    {
        var design = Nominal(await ReadAsync(Subscribe(message, channel)));

        Assert.True(design.Examples.IsEmpty());
        var gap = Assert.Single(design.Gaps());
        Assert.Equal(("SUBSCRIBE " + channel, "M", reason, "nominal"), (gap.Operation().Value, gap.Field(), gap.Reason().Text(), gap.Label().Technique.Text));
    }

    [Fact]
    public async Task What_a_schema_leads_to_out_of_the_contract_leaves_only_its_messages_without_example()
    {
        var design = Nominal(await ReadAsync("""
            channels:
              a: {subscribe: {message: {name: A, payload: {$ref: '#/components/schemas/Outer'}}}}
              b: {publish: {message: {name: B, payload: {$ref: '#/components/schemas/Inner'}}}}
              c: {publish: {message: {name: C, payload: {$ref: '#/components/schemas/Sound'}}}}
            components:
              schemas:
                Outer: {type: object, properties: {inner: {$ref: '#/components/schemas/Inner'}}}
                Inner: {type: object, properties: {outer: {$ref: '#/components/schemas/Outer'}, lost: {$ref: 'other.yaml#/Lost'}}}
                Sound: {type: object, required: [id], properties: {id: {type: integer, example: 1}}}
            """));

        Assert.Equal(["PUBLISH c C nominal"], design.Examples.Stream().Select(example => example.Operation().Value + " " + example.Name()));
        Assert.Equal([("A", GapReason.ContentElsewhere), ("B", GapReason.ContentElsewhere)], design.Gaps().Select(gap => (gap.Field(), gap.Reason())));
    }

    [Fact]
    public async Task An_operation_that_awaits_a_reply_or_carries_no_message_has_no_example()
    {
        var read = await ReadAsync($$"""
            channels: {c: {address: a, messages: {M: { {{Anything}} } } }, d: {address: d} }
            operations:
              ask: {action: send, channel: {$ref: '#/channels/c'}, reply: {channel: {$ref: '#/channels/d'} } }
              nothing: {action: receive, channel: {$ref: '#/channels/d'} }
              unsaid: {channel: {$ref: '#/channels/c'} }
              away: {action: send, channel: {$ref: './other.yaml#/c'}, messages: [{ {{Anything}} }]}
            """, "3.0.0");
        var design = Nominal(read);

        Assert.Equal(["SEND ask", "RECEIVE nothing", "SEND away"], read.OperationKeys().Select(key => key.Value));
        Assert.True(design.Examples.IsEmpty());
        Assert.Equal([("M", GapReason.ExpectsReply), ("", GapReason.ContentNotDescribed), ("", GapReason.ContentElsewhere)], design.Gaps().Select(gap => (gap.Field(), gap.Reason())));
    }

    [Fact]
    public async Task What_json_schema_writes_otherwise_than_openapi_gives_the_values_it_means()
    {
        var body = Body(await ReadAsync(Subscribe("""
            name: M, payload: {
              $id: 'https://a.test/m', $schema: 'http://json-schema.org/draft-07/schema#', type: object, discriminator: kind,
              required: [kind, any, pair, deep], properties: {
                kind: {const: created},
                any: {type: string, enum: [x], anyOf: [true, false], not: false},
                pair: {type: array, items: [{type: integer, example: 1}, {type: string}]},
                deep: {$ref: '#/channels/a/subscribe/message/payload/definitions/Deep'}},
              definitions: {Deep: {type: object, required: [n], properties: {n: {type: integer, enum: [3]}}}}}
            """)));

        Assert.StartsWith("{\"kind\":\"created\",\"any\":\"x\",\"pair\":", body, StringComparison.Ordinal);
        Assert.EndsWith(",\"deep\":{\"n\":3}}", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_example_of_the_contract_gives_the_content_and_the_headers()
    {
        var read = await ReadAsync("""
            channels:
              a:
                subscribe:
                  message:
                    name: M
                    traits: [{headers: {type: object, properties: {x-shared: {type: string}, TRACE: {type: integer}}}}]
                    headers: {allOf: [{$ref: '#/components/schemas/Traced'}], type: object, required: [trace], properties: {plain: {type: string}}}
                    payload: {type: object, properties: {id: {type: integer}, label: {type: string}}}
                    examples:
                      - {name: no-content, headers: {trace: ignored}}
                      - {name: whole, headers: {trace: T-1, x-shared: S}, payload: {id: 12, label: "été 🎉"}}
            components: {schemas: {Traced: {type: object, allOf: [{$ref: '#/components/schemas/Traced'}], properties: {trace: {type: string}}}}}
            """);
        var example = Nominal(read).Examples.Stream().Single();
        var headers = new List<string>();
        example.Request().Parameters.ForEachHeader((name, value) => headers.Add(name + "=" + value));

        var written = System.Text.Json.Nodes.JsonNode.Parse(example.Request().Body!.Json)!;
        Assert.Equal((12, "été 🎉"), (written["id"]!.GetValue<int>(), written["label"]!.GetValue<string>()));
        Assert.Equal(["trace=T-1", "x-shared=S"], headers.Where(header => !header.StartsWith("plain", StringComparison.Ordinal)));
        Assert.Contains(example.Values().Values, trace => trace.Path.Text == "eventMessage.headers.trace" && trace.Origin().Source == "contract");
    }

    [Theory]
    [InlineData("{type: integer, example: 42}", "payload: \"42\"")]
    [InlineData("{type: string, example: abc}", "payload: \"\\\"abc\\\"\"")]
    [InlineData("{type: array, items: {type: integer}, example: [1, 2]}", "payload:\n          - 1\n          - 2")]
    public async Task A_content_that_is_no_object_is_written_as_the_file_admits(string schema, string written)
    {
        var read = await ReadAsync(Subscribe("name: M, payload: " + schema));

        Assert.Contains(written, await new YamlApiExamplesWriter().WriteAsync(read.Api, Nominal(read).Examples, Token), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_content_the_example_leaves_null_is_not_sent() =>
        Assert.Equal([GapReason.ContentNotDescribed], Nominal(await ReadAsync(Subscribe("name: M, payload: {type: 'null'}"))).Gaps().Select(gap => gap.Reason()));

    [Fact]
    public async Task A_field_named_stream_is_a_field_like_another() =>
        Assert.False(Nominal(await ReadAsync(Subscribe("name: M, payload: {type: object, required: [stream], properties: {stream: {type: boolean, example: true}}}"))).Examples.IsEmpty());

    [Fact]
    public async Task Many_operations_that_share_one_large_message_are_read_once()
    {
        var channels = string.Join('\n', Enumerable.Range(0, 2_000).Select(rank => $"  c{rank}: {{subscribe: {{message: {{$ref: '#/components/messages/Big'}}}}}}"));
        var fields = string.Join(", ", Enumerable.Range(0, 1_000).Select(rank => $"f{rank}: {{type: integer}}"));

        var read = await ReadAsync($"channels:\n{channels}\ncomponents: {{messages: {{Big: {{payload: {{type: object, properties: {{{fields}}}}}}}}}}}");

        Assert.Equal(2_000, read.OperationKeys().Count);
    }

    [Fact]
    public async Task A_contract_whose_parts_multiply_is_refused()
    {
        var channels = string.Join('\n', Enumerable.Range(0, 1_000).Select(rank => $"  c{rank}: {{subscribe: {{message: {{$ref: '#/components/messages/Many'}}}}}}"));
        var messages = string.Join(", ", Enumerable.Range(0, 1_000).Select(rank => $"{{name: m{rank}}}"));

        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await ReadAsync($"channels:\n{channels}\ncomponents: {{messages: {{Many: {{oneOf: [{messages}]}}}}}}"));
    }

    [Fact]
    public async Task A_contract_nested_past_what_is_read_is_refused()
    {
        var nested = string.Concat(Enumerable.Repeat("{type: object, properties: {a: ", 46)) + "{type: string}" + string.Concat(Enumerable.Repeat("}}", 46));

        await Assert.ThrowsAsync<ContractNotSupportedException>(async () => await ReadAsync(Subscribe("name: M, payload: " + nested)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string Subscribe(string message, string channel = "a") => $"channels: {{'{channel}': {{subscribe: {{message: {{ {message} }}}}}}}}";

    private static async Task<IExampleContract> ReadAsync(string content, string version = "2.6.0") =>
        await Reader.ExampleContractAsync(new ContractDocument("a.yaml", $"asyncapi: {version}\ninfo: {{title: A, version: '1'}}\n{content}"), Token);

    private static async Task<IEnumerable<string>> NamesAsync(string content, string version = "2.6.0") =>
        Nominal(await ReadAsync(content, version)).Examples.Stream().Select(example => example.Name());

    private static string Body(IExampleContract contract) => Nominal(contract).Examples.Stream().Single().Request().Body!.Json;

    private static ExampleDesign Nominal(IExampleContract contract) =>
        new ExampleDesigner([new NominalExampleDesigner()]).Design(contract, ValueResolution.Of(new Seed("4211"), ExamplesMode.Complete, ValueLanguage.Of("fr"), new SeededDrawSource()));
}
