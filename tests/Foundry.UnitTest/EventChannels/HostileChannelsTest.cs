using System.Diagnostics;
using System.Text;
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

    private static ContractChannels Read(string text)
    {
        var watch = Stopwatch.StartNew();
        var read = new YamlChannelDescriptions().Channels(text);
        Assert.True(watch.Elapsed < Patience, $"The reading took {watch.Elapsed}.");
        return read;
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
