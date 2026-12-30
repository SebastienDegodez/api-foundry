using System.Diagnostics;
using System.Text;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.EventChanges;

/// <summary>A short contract whose parts repeat or hold one another never makes an endless comparison: it is refused as too large.</summary>
public sealed class HostileEventContractsTest
{
    /// <summary>Far above what a reading takes, far below what an unbounded one would.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("{type: object, properties: {a: NEXT, b: NEXT}}")]
    [InlineData("{allOf: [NEXT, NEXT]}")]
    [InlineData("{oneOf: [NEXT, NEXT]}")]
    [InlineData("{required: [a, b, c], allOf: [NEXT, NEXT]}")]
    public void Schemas_that_double_at_each_level_are_refused(string schema)
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/S0'}}}}}\ncomponents:\n  schemas:\n");
        for (var level = 0; level < 40; level++)
        {
            text.Append(Invariant($"    S{level}: ")).Append(schema.Replace("NEXT", Invariant($"{{$ref: '#/components/schemas/S{level + 1}'}}"), StringComparison.Ordinal)).Append('\n');
        }

        AssertRefused(text.Append("    S40: {}\n").ToString());
    }

    [Theory]
    [InlineData("{payload: {type: object, properties: {? LONG : {type: string}}}}")]
    [InlineData("{payload: {type: LONG}}")]
    [InlineData("{payload: {enum: [LONG]}}")]
    [InlineData("{headers: {type: object, properties: {? LONG : {type: string}}}}")]
    [InlineData("{name: LONG}")]
    public void One_long_text_told_by_many_channels_is_refused(string message)
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels:\n");
        for (var channel = 0; channel < 2000; channel++)
        {
            text.Append(Invariant($"  c{channel}: {{subscribe: {{message: {{$ref: '#/components/messages/M'}}}}}}\n"));
        }

        AssertRefused(text.Append("components: {messages: {M: ").Append(message).Append("}}\n").Replace("LONG", new string('x', 20_000)).ToString());
    }

    [Fact]
    public void A_long_list_looked_at_by_many_channels_is_refused()
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels:\n");
        for (var channel = 0; channel < 2000; channel++)
        {
            text.Append(Invariant($"  c{channel}: {{subscribe: {{message: {{$ref: '#/components/messages/M'}}}}}}\n"));
        }

        text.Append("components: {messages: {M: {payload: {type: object, required: [").AppendJoin(", ", Enumerable.Range(0, 5000).Select(name => Invariant($"f{name}"))).Append("]}}}}\n");

        AssertRefused(text.ToString());
    }

    [Fact]
    public void A_content_in_another_language_that_doubles_at_each_reference_is_digested_once_a_part_and_one_too_deep_refused()
    {
        static string Doubling(int levels) => "asyncapi: 2.6.0\nchannels: {orders: {subscribe: {message: {schemaFormat: application/vnd.apache.avro, payload: {$ref: '#/components/schemas/S0'}}}}}\ncomponents:\n  schemas:\n"
            + string.Concat(Enumerable.Range(0, levels).Select(level => Invariant($"    S{level}: [{{$ref: '#/components/schemas/S{level + 1}'}}, {{$ref: '#/components/schemas/S{level + 1}'}}]\n"))) + Invariant($"    S{levels}: string\n");

        Assert.Contains(Read(Doubling(40)).Facts.Values, fact => fact.Facet.Kind == FacetKind.Written);
        AssertRefused(Doubling(1000));
    }

    [Fact]
    public void Many_operations_with_many_messages_are_refused()
    {
        var text = new StringBuilder("asyncapi: 3.0.0\nchannels: {all: {messages: {");
        text.AppendJoin(", ", Enumerable.Range(0, 3000).Select(message => Invariant($"m{message}: {{}}"))).Append("}}}\noperations:\n");
        for (var operation = 0; operation < 3000; operation++)
        {
            text.Append(Invariant($"  o{operation}: {{action: send, channel: {{$ref: '#/channels/all'}}}}\n"));
        }

        AssertRefused(text.ToString());
    }

    [Theory]
    [InlineData("channels: {orders: {$ref: '#/channels/orders'}}")]
    [InlineData("channels: {orders: {subscribe: {message: {$ref: '#/components/messages/A'}}}}\ncomponents: {messages: {A: {$ref: '#/components/messages/B'}, B: {$ref: '#/components/messages/A'}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: {$ref: '#/components/schemas/A'}}}}}\ncomponents: {schemas: {A: {$ref: '#/components/schemas/A'}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: {allOf: [{$ref: '#/channels/orders/subscribe/message/payload'}]}}}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: {type: object, properties: {a: {$ref: '#/channels/orders/subscribe/message/payload'}}}}}}}")]
    [InlineData("channels: [1, 2]\nservers: hello\ncomponents: 4")]
    [InlineData("channels: {orders: 4, stock: {subscribe: [1], publish: {message: 5, traits: 6}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {payload: [1, 2], headers: 4, traits: [1, {traits: [2]}], schemaFormat: {a: 1}}}, parameters: {a: 4}}}")]
    [InlineData("channels: {orders: {subscribe: {message: {name: [1], messageId: {a: 1}, payload: {type: {a: 1}, properties: [1], required: 4, items: 5, enum: 6, oneOf: 7}}}}}")]
    [InlineData("info: 4\nchannels: {}")]
    public void Parts_that_hold_themselves_or_are_not_what_the_specification_says_never_break_the_reading(string text)
    {
        // Refused as no contract or as too large, or read without them: nothing else.
        var refusal = Record.Exception(() => Read("asyncapi: 2.6.0\n" + text));

        Assert.True(refusal is null or ContractNotReadableException, refusal?.ToString());
    }

    /// <summary>The bounds are those of a hostile contract: a large one is compared.</summary>
    [Fact]
    public void A_large_contract_is_compared()
    {
        var text = new StringBuilder("asyncapi: 2.6.0\nchannels:\n");
        for (var channel = 0; channel < 500; channel++)
        {
            text.Append(Invariant($"  c{channel}: {{subscribe: {{message: {{name: M{channel}, payload: {{type: object, properties: {{")).AppendJoin(", ", Enumerable.Range(0, 100).Select(field => Invariant($"field{field}: {{type: string}}"))).Append("}}}}}\n");
        }

        Assert.True(Read(text.ToString()).Facts.Values.Count > 150_000);
    }

    private static void AssertRefused(string text) =>
        Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => Read(text)).Reason);

    private static ContractShape Read(string text)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            return new EventContractShapes().Shape(text);
        }
        finally
        {
            Assert.True(watch.Elapsed < Patience, $"The reading took {watch.Elapsed}.");
        }
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
