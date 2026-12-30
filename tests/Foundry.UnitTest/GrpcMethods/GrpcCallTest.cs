using System.Text.Json.Nodes;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>The example of a message to send, and the messages a page shows: finite whatever a message holds.</summary>
public sealed class GrpcCallTest
{
    private static readonly GrpcServiceName Things = new("acme.v1.Things");

    [Theory]
    [InlineData("bool", "true")]
    [InlineData("double", "1.5")]
    [InlineData("float", "1.5")]
    [InlineData("int32", "1")]
    [InlineData("uint32", "1")]
    [InlineData("sint32", "1")]
    [InlineData("fixed32", "1")]
    [InlineData("sfixed32", "1")]
    [InlineData("int64", "\"1\"")]
    [InlineData("uint64", "\"1\"")]
    [InlineData("sint64", "\"1\"")]
    [InlineData("fixed64", "\"1\"")]
    [InlineData("sfixed64", "\"1\"")]
    [InlineData("bytes", "\"Ynl0ZXM=\"")]
    [InlineData("string", "\"string\"")]
    [InlineData(".google.protobuf.Timestamp", "\"2026-01-01T00:00:00Z\"")]
    [InlineData(".google.protobuf.Duration", "\"1s\"")]
    [InlineData(".google.protobuf.FieldMask", "\"\"")]
    [InlineData(".google.protobuf.Empty", "{}")]
    [InlineData(".google.protobuf.Struct", "{}")]
    [InlineData(".google.protobuf.Value", "\"string\"")]
    [InlineData(".google.protobuf.ListValue", "[]")]
    [InlineData(".google.protobuf.DoubleValue", "1.5")]
    [InlineData(".google.protobuf.FloatValue", "1.5")]
    [InlineData(".google.protobuf.Int64Value", "\"1\"")]
    [InlineData(".google.protobuf.UInt64Value", "\"1\"")]
    [InlineData(".google.protobuf.Int32Value", "1")]
    [InlineData(".google.protobuf.UInt32Value", "1")]
    [InlineData(".google.protobuf.BoolValue", "true")]
    [InlineData(".google.protobuf.StringValue", "\"string\"")]
    [InlineData(".google.protobuf.BytesValue", "\"Ynl0ZXM=\"")]
    [InlineData(".google.protobuf.Any", null)]
    [InlineData(".google.protobuf.NullValue", null)]
    [InlineData(".google.protobuf.Unknown", null)]
    [InlineData(".google.type.Money", null)]
    public void Each_type_is_written_in_JSON_as_protobuf_does(string type, string? json) =>
        Assert.Equal(json is null ? "{}" : $$"""{"x":{{json}}}""", Example(Message("A", Field("x", type))));

    [Theory]
    [InlineData("string", "string")]
    [InlineData("bool", "true")]
    [InlineData("int64", "1")]
    public void The_key_of_a_map_is_a_text(string key, string written) =>
        Assert.Equal("{\"x\":{\"" + written + "\":1}}", Example(Message("A", Field("x", "int32", GrpcLabel.Map, key))));

    [Fact]
    public void A_field_is_left_out_when_it_is_deprecated_unknown_or_holds_what_is_being_written()
    {
        var example = Example(
            Message("A", Field("old", "string", deprecated: true), Field("must", "string", GrpcLabel.Required, deprecated: true), Field("lost", ".b.Lost"), Field("losts", ".b.Lost", GrpcLabel.Repeated),
                Field("table", ".b.Lost", GrpcLabel.Map, "string"), Field("b", ".b.B"), Field("again", ".b.B")),
            Message("B", Field("a", ".b.A"), Field("x", "string")));

        Assert.Equal("""{"must":"string","b":{"x":"string"},"again":{"x":"string"}}""", example);
    }

    [Fact]
    public void One_field_of_each_choice_is_given_the_first_that_can_be()
    {
        var example = Example(Message(
            "A", Field("old", "string", GrpcLabel.OneOf, "one", deprecated: true), Field("lost", ".b.Lost", GrpcLabel.OneOf, "one"), Field("x", "string", GrpcLabel.OneOf, "one"), Field("y", "string", GrpcLabel.OneOf, "one"),
            Field("z", "string", GrpcLabel.OneOf, "two")));

        Assert.Equal("""{"x":"string","z":"string"}""", example);
    }

    [Theory]
    [InlineData("ZERO=0,ONE=1", "\"ONE\"")]
    [InlineData("ZERO=0,-ONE=1,TWO=2", "\"TWO\"")]
    [InlineData("ZERO=0,-ONE=1", "\"ZERO\"")]
    [InlineData("", null)]
    public void An_enumeration_gives_a_value_in_use_that_chooses_something(string values, string? json)
    {
        var enumeration = new GrpcEnumeration(Named(".b.E"), [.. values.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(value => new GrpcValue(
            new(value.TrimStart('-').Split('=')[0], new(null, value.StartsWith('-'))), int.Parse(value.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture)))]);

        Assert.Equal(json is null ? "{}" : $$"""{"x":{{json}}}""", Compact(GrpcCall.Of(new([Message("A", Field("x", ".b.E"))], [enumeration]), Things, Method())!));
    }

    [Fact]
    public void An_example_that_would_be_too_large_or_too_deep_is_none()
    {
        Assert.NotNull(Call(Wide(499)));
        Assert.Null(Call(Wide(500)));
        Assert.NotNull(Call([.. Nested(62)]));
        Assert.Null(Call([.. Nested(63)]));
        // Each message holds the next one twice: 2^40 values, were they counted once written.
        Assert.Null(Call([.. Enumerable.Range(0, 40).Select(rank => Message(NameOf(rank), Field("a", ".b." + NameOf(rank + 1)), Field("b", ".b." + NameOf(rank + 1)))), Message(NameOf(40), Field("x", "string"))]));
    }

    [Fact]
    public void Nobody_calls_a_method_whose_message_nobody_holds() => Assert.Null(GrpcCall.Of(new([], []), Things, Method()));

    [Theory]
    [InlineData("acme.v1.Things", ".acme.v1.A", "A")]
    [InlineData("acme.v1.Things", ".acme.v1.A.B", "A.B")]
    [InlineData("acme.v1.Things", ".acme.v10.A", "acme.v10.A")]
    [InlineData("acme.v1.Things", ".A", ".A")]
    [InlineData("acme.v1.Things", "string", "string")]
    [InlineData("Things", ".A", ".A")]
    [InlineData("Things", ".acme.A", "acme.A")]
    public void A_type_is_named_as_the_file_of_the_service_does(string service, string type, string shown) => Assert.Equal(shown, new GrpcServiceName(service).Shown(type));

    [Fact]
    public void A_page_shows_twenty_messages_and_a_thousand_fields_of_each_and_counts_the_others()
    {
        var types = new GrpcTypes([.. Nested(23), .. Wide(1_001, "Wide")], []);
        var messages = GrpcMessages.Of(types, ".b.A");

        Assert.Equal((20, 3), (messages.Shown.Count, messages.LeftOut));
        Assert.Equal((1, 0), (GrpcMessages.Of(types, ".b.Wide").Shown.Count, GrpcMessages.Of(types, ".b.Wide").LeftOut));
        var wide = types.Message(".b.Wide")!.Members;
        Assert.Equal((1_000, 1), (wide.Shown().Count(), wide.LeftOut()));
        Assert.Equal(0, types.Message(".b.A")!.Members.LeftOut());
        Assert.Empty(GrpcMessages.Of(types, ".google.protobuf.Empty").Shown);
    }

    [Theory]
    [InlineData(4_999_500, true)]
    [InlineData(5_000_000, false)]
    public void A_page_is_as_long_as_what_the_contract_says(int length, bool fits)
    {
        var said = new string('a', length);
        GrpcPage Page(GrpcTypes types) => GrpcPage.Of(types, Method().Exchange);
        var asked = Message("A", Field("x", ".b.E"));
        var enumeration = new GrpcEnumeration(Named(".b.E"), [new(Named("ONE"), 1)]);
        Assert.All(
            new GrpcTypes[]
            {
                new([asked with { Naming = new(".b.A", new(said, false)) }], [enumeration]),
                new([Message("A", new GrpcField(new("x", new(said, false)), new(1, new("string", new(GrpcLabel.Singular, null)))))], []),
                new([new GrpcMessage(Named(".b.A"), new([], [said]))], []),
                new([asked], [enumeration with { Naming = new(".b.E", new(said, false)) }]),
                new([asked], [enumeration with { Values = [new(new("ONE", new(said, false)), 1)] }]),
            },
            types => Assert.Equal(fits, Page(types).Fits(types)));
    }

    private static string Example(params GrpcMessage[] messages) => Compact(Call(messages)!);

    private static string Compact(GrpcCall call) => JsonNode.Parse(call.Message())!.ToJsonString();

    private static GrpcCall? Call(params GrpcMessage[] messages) => GrpcCall.Of(new(messages, []), Things, Method());

    private static GrpcMethod Method() => new(Named("Get"), new(new(".b.A", false), new(".google.protobuf.Empty", false)));

    private static GrpcMessage[] Wide(int fields, string name = "A") => [Message(name, [.. Enumerable.Range(0, fields).Select(rank => Field("f" + rank, "string"))])];

    /// <summary>So many messages, each within the one before.</summary>
    private static IEnumerable<GrpcMessage> Nested(int levels) =>
        Enumerable.Range(0, levels).Select(rank => Message(NameOf(rank), rank == levels - 1 ? Field("x", "string") : Field("m", ".b." + NameOf(rank + 1))));

    private static string NameOf(int rank) => rank == 0 ? "A" : "M" + rank;

    private static GrpcMessage Message(string name, params GrpcField[] fields) => new(Named(".b." + name), new([.. fields], []));

    private static GrpcField Field(string name, string type, GrpcLabel label = GrpcLabel.Singular, string? of = null, bool deprecated = false) =>
        new(new(name, new(null, deprecated)), new(1, new(type, new(label, of))));

    private static GrpcNaming Named(string name) => new(name, GrpcWords.None);
}
