using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.EventChannels;

/// <summary>What Contract governance reads of the channels of an AsyncAPI contract, part by part, and what it says when it cannot.</summary>
public sealed class ChannelDescriptionsTest
{
    [Fact]
    public void A_text_that_cannot_be_read_describes_nothing() => Assert.Null(new ContractChannelsDescriptions(new YamlChannelDescriptions()).Channels("openapi: 3.1.0"));

    [Fact]
    public void A_text_that_can_be_read_is_told() =>
        Assert.Equal("SUBSCRIBE orders", Assert.Single(new ContractChannelsDescriptions(new YamlChannelDescriptions()).Channels("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {}}}")!.Channels).Operation);

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("asyncapi: 1.2.0\ntopics: {}")]
    [InlineData("asyncapi: [2")]
    public void A_text_that_is_no_AsyncAPI_document_is_refused(string text) => Assert.Throws<ContractNotReadableException>(() => new YamlChannelDescriptions().Channels(text));

    [Fact]
    public void A_channel_of_the_second_version_gives_one_operation_for_each_way()
    {
        var channels = Second("channels: {orders: {publish: {}, subscribe: {}}}");

        Assert.Equal([("SUBSCRIBE orders", ChannelDirection.Sends), ("PUBLISH orders", ChannelDirection.Receives)], channels.Select(channel => (channel.Operation, channel.Direction)));
        Assert.All(channels, channel => Assert.Equal("orders", channel.Address));
    }

    [Fact]
    public void An_operation_of_the_third_version_that_names_neither_channel_nor_known_action_is_told_as_such()
    {
        var channel = Assert.Single(Channels("asyncapi: 3.0.0\noperations: {watch: {action: watch}}"));

        Assert.Equal(("WATCH watch", ChannelDirection.Unsaid, null, null), (channel.Operation, channel.Direction, channel.Address, channel.Servers));
        Assert.Empty(channel.Messages);
    }

    [Fact]
    public void What_an_operation_and_a_message_do_not_say_themselves_their_traits_say()
    {
        var channel = Assert.Single(Second("""
            channels:
              orders:
                subscribe:
                  traits: [{$ref: '#/components/operationTraits/shared'}]
                  message:
                    name: Created
                    headers: {type: object, properties: {id: {type: string}}}
                    traits: [{title: Shared, contentType: application/cloudevents+json, headers: {type: object, properties: {id: {type: integer}, trace: {type: string}}}}]
            components: {operationTraits: {shared: {summary: Told by the trait}}}
            """));

        Assert.Equal("Told by the trait", channel.Purpose);
        var message = Assert.Single(channel.Messages);
        Assert.Equal(("Created", "Shared", "application/cloudevents+json"), (message.Name, message.Title, message.ContentType));
        Assert.Equal([("id", "string"), ("trace", "string")], message.Headers!.Fields.Select(field => (field.Name, field.Type.Kind)));
    }

    [Fact]
    public void A_message_without_name_nor_content_says_neither()
    {
        var message = Assert.Single(Assert.Single(Second("channels: {orders: {subscribe: {message: {summary: Something}}}}")).Messages);

        Assert.Equal((null, "Something", null, null), (message.Name, message.Description, message.ContentType, message.Headers));
        Assert.Equal((null, true, null), (message.Payload.Type, message.Payload.Readable, message.Payload.Format));
    }

    [Theory]
    [InlineData("42", "42")]
    [InlineData("4.20", "4.20")]
    [InlineData("'  '", null)]
    public void A_title_is_told_when_it_is_written_as_a_number_and_not_when_it_is_blank(string written, string? told) =>
        Assert.Equal(told, Assert.Single(Assert.Single(Second($"channels: {{orders: {{subscribe: {{message: {{title: {written}}}}}}}}}")).Messages).Title);

    [Theory]
    [InlineData("{$ref: 'https://acme.test/orders.yaml#/Order'}")]
    [InlineData("{$ref: '#/components/schemas/Missing'}")]
    [InlineData("{allOf: [{$ref: 'orders.yaml#/Order'}]}")]
    public void A_content_that_is_not_in_the_document_is_unreadable_the_others_are_read(string payload)
    {
        var messages = Assert.Single(Second("channels: {orders: {subscribe: {message: {oneOf: [{name: A, payload: " + payload + "}, {name: B, payload: {type: string}}]}}}}")).Messages;

        Assert.Equal([(false, 0), (true, 0)], messages.Select(message => (message.Payload.Readable, message.Payload.Fields.Count)));
        Assert.Equal("string", messages[1].Payload.Type?.Kind);
    }

    [Theory]
    [InlineData("messages.yaml#/Order", null)]
    [InlineData("#/components/messages/Missing", "Missing")]
    public void A_message_that_is_not_in_the_document_is_unreadable(string reference, string? name)
    {
        var message = Assert.Single(Assert.Single(Second("defaultContentType: application/json\nchannels: {orders: {subscribe: {message: {$ref: '" + reference + "'}}}}")).Messages);

        Assert.Equal((name, false, null, null), (message.Name, message.Payload.Readable, message.ContentType, message.Headers));
    }

    [Theory]
    [InlineData("{subscribe: {message: {$ref: '#/components/messages/Order'}}}")]
    [InlineData("{subscribe: {message: {$ref: '#/components/messages/Alias'}}}")]
    public void A_shared_message_that_is_one_of_several_gives_each_of_them(string channel)
    {
        var messages = Assert.Single(Second("channels: {orders: " + channel + "}\n" + """
            components:
              messages:
                Alias: {$ref: '#/components/messages/Order'}
                Order: {oneOf: [{$ref: '#/components/messages/Paid'}, {name: Refunded, payload: {type: string}}, {$ref: 'other.yaml#/Lost'}]}
                Paid: {payload: {type: object}}
            """)).Messages;

        Assert.Equal([("Paid", true), ("Refunded", true), (null, false)], messages.Select(message => (message.Name, message.Payload.Readable)));
    }

    [Theory]
    [InlineData("channels.yaml#/orders")]
    [InlineData("#/channels/missing")]
    public void An_operation_whose_channel_is_not_in_the_document_says_so_and_names_no_server(string reference)
    {
        var channel = Assert.Single(Channels("asyncapi: 3.0.0\nservers: {a: {host: a.test}}\noperations: {pay: {action: receive, summary: Payer, channel: {$ref: '" + reference + "'}}}"));

        Assert.Equal((true, true, "Payer", null), (channel.Unresolved, channel.Readable, channel.Purpose, channel.Address));
        Assert.Empty(channel.Messages);
        Assert.Empty(channel.Servers!);
    }

    [Fact]
    public void A_channel_of_the_second_version_that_is_not_in_the_document_says_so_whatever_the_way()
    {
        var channels = Second("channels: {orders: {$ref: 'channels.yaml#/orders'}, silent: }");

        Assert.Equal([("SUBSCRIBE orders", true), ("PUBLISH orders", true)], channels.Select(channel => (channel.Operation, channel.Unresolved)));
    }

    [Fact]
    public void A_channel_in_the_document_is_no_unresolved_one() => Assert.False(Assert.Single(Second("channels: {orders: {subscribe: {}}}")).Unresolved);

    [Fact]
    public void A_server_a_channel_refers_to_in_another_file_is_named_by_its_reference() =>
        Assert.Equal(["other.yaml#/servers/a"], Assert.Single(Channels("asyncapi: 3.0.0\nchannels: {c: {servers: [{$ref: 'other.yaml#/servers/a'}]}}\noperations: {pay: {action: send, channel: {$ref: '#/channels/c'}}}")).Servers);

    [Theory]
    [InlineData("application/vnd.oai.openapi;version=3.0.0", null)]
    [InlineData("application/vnd.apache.avro+json;version=1.9.0", "Avro")]
    [InlineData("application/x-protobuf", "Protobuf")]
    [InlineData("application/raml+yaml;version=1.0", "application/raml+yaml;version=1.0")]
    public void A_content_says_its_language_when_it_is_no_JSON_schema(string format, string? told) =>
        Assert.Equal(told, Assert.Single(Assert.Single(Second("channels: {orders: {subscribe: {message: {schemaFormat: '" + format + "', payload: {type: object}}}}}")).Messages).Payload.Format);

    [Fact]
    public void The_name_of_a_language_is_cut_when_it_is_endless() =>
        Assert.Equal(100, Assert.Single(Assert.Single(Second("channels: {orders: {subscribe: {message: {schemaFormat: '" + new string('x', 5000) + "', payload: {}}}}}")).Messages).Payload.Format!.Length);

    [Fact]
    public void A_server_says_each_way_in_and_whether_it_opens_without_any()
    {
        var servers = new YamlChannelDescriptions().Channels("""
            asyncapi: 2.6.0
            servers:
              all: {url: 'a.test', protocol: kafka, security: [{user: [], bearer: []}, {key: []}, {}, {gone: []}]}
              bare: {protocol: amqp}
            components:
              securitySchemes: {user: {type: userPassword}, bearer: {type: http, scheme: bearer}, key: {type: apiKey, in: user}}
            """).Servers;

        Assert.Equal(["userPassword + http bearer", "apiKey user", "undefined gone"], servers[0].Access!.Security);
        Assert.True(servers[0].Access!.Optional);
        Assert.Equal((null, "amqp", null), (servers[1].Address, servers[1].Protocol, servers[1].Access));
    }

    [Theory]
    [InlineData("servers.yaml#/a")]
    [InlineData("#/components/servers/gone")]
    public void A_server_that_is_not_in_the_document_says_so(string reference)
    {
        var servers = new YamlChannelDescriptions().Channels("asyncapi: 3.0.0\nservers: {a: {$ref: '" + reference + "'}, b: {$ref: '#/components/servers/b'}, c: {}}\ncomponents: {servers: {b: {host: b.test}}}").Servers;

        Assert.Equal([("a", null, true), ("b", "b.test", false), ("c", null, false)], servers.Select(server => (server.Name, server.Address, server.Unresolved)));
    }

    [Theory]
    [InlineData("traits: [{title: Shared}, {$ref: 'traits.yaml#/shared'}]", false, 0)]
    [InlineData("traits: [{$ref: '#/components/messageTraits/gone'}]", false, 0)]
    [InlineData("headers: {type: object, properties: {id: {type: string}}}, traits: [{$ref: 'traits.yaml#/shared'}]", false, 1)]
    [InlineData("headers: {type: object, properties: {id: {type: string}}}, traits: [{$ref: '#/components/messageTraits/here'}]", true, 1)]
    public void The_headers_of_a_message_are_unread_when_a_trait_of_it_is_not_in_the_document(string message, bool readable, int fields)
    {
        var headers = Assert.Single(Assert.Single(Second("channels: {orders: {subscribe: {message: {" + message + "}}}}\ncomponents: {messageTraits: {here: {title: Here}}}")).Messages).Headers;

        Assert.Equal((readable, fields), (headers!.Readable, headers.Fields.Count));
    }

    [Fact]
    public void An_operation_of_the_third_version_says_what_it_asks_itself()
    {
        var channel = Assert.Single(Channels("asyncapi: 3.0.0\noperations: {pay: {action: receive, security: [{type: X509}, {$ref: '#/components/securitySchemes/gone'}]}}"));

        Assert.Equal(["X509", "undefined gone"], channel.Access!.Security);
        Assert.False(channel.Access.Optional);
    }

    [Fact]
    public void A_schema_that_holds_itself_is_read_once()
    {
        var message = Assert.Single(Assert.Single(Second("""
            channels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/Node'}}}}}
            components: {schemas: {Node: {type: object, properties: {children: {type: array, items: {$ref: '#/components/schemas/Node'}}}}}}
            """)).Messages);

        Assert.Equal(["children", "children[].children"], message.Payload.Fields.Select(field => field.Name));
    }

    private static IReadOnlyList<DescribedChannel> Second(string text) => Channels("asyncapi: 2.6.0\n" + text);

    private static IReadOnlyList<DescribedChannel> Channels(string text) => new YamlChannelDescriptions().Channels(text).Channels;
}
