using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.EventChannels;

/// <summary>A short contract whose parts repeat or hold one another never makes an endless description: it is cut, and says so.</summary>
public sealed class HostileChannelsTest
{
    /// <summary>Far above what a reading takes, far below what an unbounded one would.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public void Schemas_that_double_at_each_level_leave_the_content_unread()
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/S0'}}}}}\ncomponents:\n  schemas:\n");
        for (var level = 0; level < 40; level++)
        {
            text.Append(Invariant($"    S{level}: {{type: object, properties: {{a: {{$ref: '#/components/schemas/S{level + 1}'}}, b: {{$ref: '#/components/schemas/S{level + 1}'}}}}}}\n"));
        }

        text.Append("    S40: {type: string}\n");

        var payload = Assert.Single(Assert.Single(Read(text.ToString()).Channels).Messages).Payload;

        Assert.False(payload.Readable);
        Assert.Empty(payload.Fields);
    }

    /// <summary>
    /// Each field of this schema looks at the 5 001 schemas it combines: a thousand fields pass the five million looked at. The schema
    /// says itself all a field is read for, so that none is searched for in those it combines.
    /// </summary>
    [Theory]
    [InlineData(900, true)]
    [InlineData(1000, false)]
    public void Fields_that_each_combine_thousands_of_schemas_leave_the_content_unread(int fields, bool readable)
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/Order'}}}}}\ncomponents:\n  schemas:\n    Many: {allOf: [");
        text.AppendJoin(", ", Enumerable.Repeat("{}", 5000))
            .Append("], type: string, format: a, x-unit: a, enum: [a], minimum: 1, exclusiveMinimum: false, maximum: 2, exclusiveMaximum: false, minLength: 1, maxLength: 2, ")
            .Append("pattern: a, minItems: 1, maxItems: 2, description: a, default: a, example: a, examples: [a], deprecated: false}\n    Order:\n      properties:\n");
        for (var field = 0; field < fields; field++)
        {
            text.Append(Invariant($"        f{field}: {{$ref: '#/components/schemas/Many'}}\n"));
        }

        Assert.Equal(readable, Assert.Single(Assert.Single(Read(text.ToString()).Channels).Messages).Payload.Readable);
    }

    [Fact]
    public void One_long_text_told_by_many_channels_ends_with_channels_left_out()
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels:\n");
        for (var channel = 0; channel < 2000; channel++)
        {
            text.Append(Invariant($"  c{channel}: {{subscribe: {{message: {{$ref: '#/components/messages/M'}}}}}}\n"));
        }

        text.Append("components: {messages: {M: {description: '").Append('x', 20_000).Append("'}}}\n");

        var channels = Read(text.ToString()).Channels;

        Assert.Equal(2000, channels.Count);
        Assert.True(channels[0].Readable);
        Assert.False(channels[^1].Readable);
        Assert.Empty(channels[^1].Messages);
        Assert.True(channels.Sum(channel => channel.Messages.Sum(message => (long)message.Description!.Length)) <= 5_000_000);
    }

    /// <summary>One long text of each kind a description keeps, told by two thousand operations.</summary>
    [Theory]
    [InlineData("the address", "{address: LONG}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the name of a server", "{servers: [LONG]}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the name of a server referred to", "{servers: [{$ref: '#/servers/LONG'}]}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the key of a message", "{messages: {? LONG : {}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the reference to a message", "{messages: {m: {$ref: '#/components/messages/LONG'}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the key of a parameter", "{parameters: {? LONG : {}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the type of a content", "{messages: {m: {payload: {type: LONG}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the format of a content", "{messages: {m: {payload: {type: string, format: LONG}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the unit of a content", "{messages: {m: {payload: {type: string, x-unit: LONG}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the items of a content", "{messages: {m: {payload: {type: array, items: {type: LONG}}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the type of a field", "{messages: {m: {payload: {properties: {a: {type: LONG}}}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the type of the items of a field", "{messages: {m: {payload: {properties: {a: {type: array, items: {type: LONG}}}}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the lowest value of a field", "{messages: {m: {payload: {properties: {a: {minimum: LONG}}}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("the highest value of a field", "{messages: {m: {payload: {properties: {a: {maximum: LONG}}}}}}", "{action: send, channel: {$ref: '#/channels/c'}}")]
    [InlineData("a security scheme", "{}", "{action: send, security: [{type: LONG}]}")]
    [InlineData("the scheme of a security scheme", "{}", "{action: send, security: [{type: http, scheme: LONG}]}")]
    [InlineData("the key of a security scheme", "{}", "{action: send, security: [{type: httpApiKey, in: header, name: LONG}]}")]
    [InlineData("the name of an undefined security scheme", "{}", "{action: send, security: [{$ref: '#/components/securitySchemes/LONG'}]}")]
    public void Any_long_text_told_by_many_operations_ends_with_channels_or_contents_left_out(string part, string channel, string operation)
    {
        var read = Read(Shared(channel, operation));

        Assert.Equal(2000, read.Channels.Count);
        Assert.True(read.Channels[0].Readable, part);
        Assert.False(read.Channels[^1].Readable && read.Channels[^1].Messages.All(message => message.Payload.Readable), part);
        AssertBounded(read);
    }

    [Fact]
    public void A_long_action_told_by_many_operations_is_refused() =>
        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => Read(Shared("{}", "{action: LONG}"))).Reason);

    [Theory]
    [InlineData("{url: LONG}")]
    [InlineData("{security: [{gone: []}, {? LONG : []}]}")]
    public void A_long_text_told_by_many_servers_never_makes_an_endless_description(string server)
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels: {}\ncomponents: {shared: ").Append(server.Replace("LONG", new string('x', 2000), StringComparison.Ordinal)).Append("}\nservers:\n");
        for (var one = 0; one < 20_000; one++)
        {
            text.Append(Invariant($"  s{one}: {{$ref: '#/components/shared'}}\n"));
        }

        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => Read(text.ToString())).Reason);
    }

    [Fact]
    public void Many_operations_with_many_messages_are_bounded()
    {
        var text = new StringBuilder("asyncapi: 3.0.0\nchannels: {all: {messages: {");
        text.AppendJoin(", ", Enumerable.Range(0, 1000).Select(message => Invariant($"m{message}: {{}}"))).Append("}}}\noperations:\n");
        for (var operation = 0; operation < 2000; operation++)
        {
            text.Append(Invariant($"  o{operation}: {{action: send, channel: {{$ref: '#/channels/all'}}}}\n"));
        }

        var channels = Read(text.ToString()).Channels;

        Assert.True(channels.Sum(channel => channel.Messages.Count) <= 100_000);
        Assert.Contains(channels, channel => !channel.Readable);
    }

    [Theory]
    [InlineData("channels: {orders: {$ref: '#/channels/orders'}}")]
    [InlineData("channels: {orders: {subscribe: {message: {$ref: '#/components/messages/A'}}}}\ncomponents: {messages: {A: {$ref: '#/components/messages/B'}, B: {$ref: '#/components/messages/A'}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/A'}}}}}\ncomponents: {schemas: {A: {$ref: '#/components/schemas/A'}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: {allOf: [{$ref: '#/channels/orders/subscribe/message/payload'}]}}}}}")]
    [InlineData("channels: [1, 2]\nservers: hello\ncomponents: 4")]
    [InlineData("channels: {orders: 4, stock: {subscribe: [1], publish: {message: 5, traits: 6, security: {a: 1}}, servers: {a: b}, parameters: [1]}}\nservers: {a: 4, b: {security: 5, variables: 6, url: '{x}'}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: [1, 2], headers: 4, traits: [1, {traits: [2]}], schemaFormat: {a: 1}}}, parameters: {a: 4, b: {schema: 5}}}}")]
    public void Parts_that_are_not_what_the_specification_says_never_break_the_reading(string text)
    {
        // Refused as no contract, or read without them: nothing else.
        var refusal = Record.Exception(() => Read("asyncapi: 2.6.0\n" + text));

        Assert.True(refusal is null or ContractNotReadableException, refusal?.ToString());
    }

    /// <summary>A contract whose two thousand operations refer to this one, on this channel.</summary>
    private static string Shared(string channel, string operation)
    {
        var text = new StringBuilder("asyncapi: 3.0.0\nchannels: {c: ").Append(channel).Append("}\ncomponents: {operations: {shared: ").Append(operation).Append("}}\noperations:\n");
        for (var one = 0; one < 2000; one++)
        {
            text.Append(Invariant($"  o{one}: {{$ref: '#/components/operations/shared'}}\n"));
        }

        return text.Replace("LONG", new string('x', 20_000)).ToString();
    }

    /// <summary>The characters of the whole description stay near the length of the bounds, far below the forty million an unbounded one would keep.</summary>
    private static void AssertBounded(ContractChannels read) => Assert.InRange(JsonSerializer.Serialize(read).Length, 0, 25_000_000);

    private static ContractChannels Read(string text)
    {
        var watch = Stopwatch.StartNew();
        var read = new YamlChannelDescriptions().Channels(text);
        Assert.True(watch.Elapsed < Patience, $"The reading took {watch.Elapsed}.");
        return read;
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
