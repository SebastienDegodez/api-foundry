using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.GraphQlChanges;

namespace Foundry.UnitTest.GrpcChanges;

/// <summary>
/// The rules by which two versions of a gRPC service are compared, those of Protocol Buffers on updating a message (protobuf.dev, « Updating
/// A Message Type »), each change alone: its place, its kind, its value, its sign and its verdict.
/// </summary>
public sealed class GrpcComparisonTest
{
    private const string Head = "syntax = \"proto3\"; package a.v1; service S { rpc Do (In) returns (Out); } message In { Shared shared = 1; } ";

    [Theory]
    [InlineData("int32", "int64")]
    [InlineData("int32", "uint32")]
    [InlineData("uint64", "bool")]
    [InlineData("bool", "int32")]
    [InlineData("sint32", "sint64")]
    [InlineData("fixed32", "sfixed32")]
    [InlineData("sfixed64", "fixed64")]
    [InlineData("string", "bytes")]
    [InlineData("bytes", "Shared")]
    [InlineData("Shared", "bytes")]
    [InlineData("Color", "int32")]
    [InlineData("uint64", "Color")]
    [InlineData("string", "repeated string")]
    [InlineData("repeated bytes", "bytes")]
    [InlineData("Shared", "repeated Shared")]
    [InlineData("repeated int32", "repeated int64")]
    [InlineData("repeated string", "bytes")]
    [InlineData("map<string, int32>", "map<string, int64>")]
    [InlineData("map<int32, Shared>", "map<int64, Shared>")]
    public void A_type_written_alike_is_risky(string was, string becomes) => Assert.Equal([$"MESSAGE Out/received/f retyped-alike {was} → {becomes} added risky"], OfField(was, becomes));

    [Theory]
    [InlineData("int32", "sint32")]
    [InlineData("int32", "string")]
    [InlineData("int32", "fixed32")]
    [InlineData("fixed32", "fixed64")]
    [InlineData("float", "double")]
    [InlineData("float", "fixed32")]
    [InlineData("string", "Shared")]
    [InlineData("Color", "bool")]
    [InlineData("Color", "sint32")]
    [InlineData("Color", "Shape")]
    [InlineData("Color", "string")]
    [InlineData("Shared", "Out")]
    [InlineData("Shared", "Color")]
    [InlineData("google.protobuf.Timestamp", "google.protobuf.Duration")]
    [InlineData("int32", "repeated int32")]
    [InlineData("repeated Color", "Color")]
    [InlineData("map<string, int32>", "map<string, string>")]
    [InlineData("map<string, int32>", "map<int32, int32>")]
    [InlineData("map<string, Shared>", "repeated Shared")]
    [InlineData("Shared", "map<string, Shared>")]
    public void A_type_the_former_code_does_not_read_is_breaking(string was, string becomes) => Assert.Equal([$"MESSAGE Out/received/f retyped {was} → {becomes} added breaking"], OfField(was, becomes));

    [Theory]
    [InlineData("string a = 1;", "string a = 2;", "a renumbered 1 → 2 added breaking")]
    [InlineData("string a = 1;", "string b = 1;", "a renamed b added risky")]
    [InlineData("string a = 1;", "string b = 1 [deprecated = true];", "a renamed b added risky|a obsolete  added compatible")]
    [InlineData("string a = 1; string b = 2;", "string b = 1; string a = 2;", "a renumbered 1 → 2 added breaking|b renumbered 2 → 1 added breaking")]
    [InlineData("string a = 1;", "string a = 1; string b = 2;", "b field  added compatible")]
    [InlineData("string a = 1; string b = 2;", "string a = 1; reserved 2;", "b field  removed risky")]
    [InlineData("string a = 1; string b = 2;", "string a = 1; reserved 2; reserved \"b\";", "b field  removed risky")]
    [InlineData("string a = 1; string b = 2;", "string a = 1; reserved 1 to 3;", "b field  removed risky")]
    [InlineData("string a = 1; string b = 2;", "string a = 1; reserved 3 to max;", "b field  removed risky|b unreserved 2 added risky")]
    [InlineData("string a = 1; string b = 2;", "string a = 2;", "a renumbered 1 → 2 added breaking|b field  removed risky")]
    [InlineData("string a = 1; reserved 4;", "string a = 1; int32 b = 4;", "b field  added compatible| reused b = 4 added breaking")]
    [InlineData("string a = 1; reserved 4;", "string a = 4;", "a renumbered 1 → 4 added breaking| reused a = 4 added breaking")]
    [InlineData("string a = 1; reserved 4;", "string a = 1;", " unreserved 4 added risky")]
    [InlineData("string a = 1; reserved 4 to 9;", "string a = 1; reserved 6;", " unreserved 4 to 5 added risky| unreserved 7 to 9 added risky")]
    [InlineData("string a = 1; reserved 4 to 9;", "string a = 1; reserved 2 to 4, 9 to 12;", " unreserved 5 to 8 added risky")]
    [InlineData("string a = 1; reserved 4 to 9;", "string a = 1; reserved 2 to 20;", "")]
    [InlineData("string a = 1; reserved 4, 6, 8 to 9;", "string a = 1; reserved 4 to 6;", " unreserved 8 to 9 added risky")]
    [InlineData("string a = 1; reserved 4 to 5, 6;", "string a = 1; reserved 6, 5, 4;", "")]
    [InlineData("string a = 1;", "optional string a = 1;", "a presence  added risky")]
    [InlineData("optional string a = 1;", "string a = 1;", "a presence  removed risky")]
    [InlineData("optional Color a = 1;", "Color a = 1;", "a presence  removed risky")]
    [InlineData("optional Shared a = 1;", "Shared a = 1;", "")]
    [InlineData("optional int32 a = 1;", "int64 a = 1;", "a retyped-alike int32 → int64 added risky")]
    [InlineData("string a = 1;", "string a = 1 [json_name = \"x\", deprecated = true];", "a obsolete  added compatible")]
    [InlineData("string a = 1 [deprecated = true];", "string a = 1 [deprecated = false];", "a obsolete  removed compatible")]
    [InlineData("string a = 1;", "string a = 1; option deprecated = true;", " obsolete  added compatible")]
    [InlineData("string a = 1;", "string a = 1; option deprecated = false; option (my.rule) = { deprecated: true };", "")]
    [InlineData("optional string a = 1;", "oneof g { string a = 1; }", "a regrouped-alike g added risky")]
    [InlineData("oneof g { string a = 1; }", "string a = 1;", "a regrouped-alike g removed risky")]
    [InlineData("string a = 1; string b = 2;", "oneof g { string a = 1; string b = 2; }", "a regrouped g added breaking|b regrouped g added breaking")]
    [InlineData("oneof g { string a = 1; string b = 2; }", "string a = 1; oneof g { string b = 2; }", "a regrouped g removed breaking")]
    [InlineData("oneof g { string a = 1; string b = 2; }", "oneof h { string a = 1; string b = 2; }", "a regrouped-alike h added risky|b regrouped-alike h added risky")]
    [InlineData("oneof g { string a = 1; string b = 2; }", "oneof g { string a = 1; } oneof h { string b = 2; }", "b regrouped h added breaking")]
    [InlineData("string a = 1; oneof g { string b = 2; }", "oneof g { string b = 2; string a = 1; }", "a regrouped g added breaking")]
    [InlineData("string a = 1; oneof g { string b = 2; }", "oneof g { string a = 1; } reserved 2;", "a regrouped-alike g added risky|b field  removed risky")]
    [InlineData("oneof g { string b = 2; }", "oneof g { string b = 2; string a = 1; }", "a field  added compatible")]
    public void The_fields_of_a_message_are_compared(string was, string becomes, string expected) =>
        Assert.Equal(expected.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(change => "MESSAGE Out/received" + (change[0] == ' ' ? "" : "/") + change).Order(), Changes(Out(was), Out(becomes)).Order());

    [Theory]
    [InlineData("A = 0; B = 1;", "A = 0;", "=/B enum-value B removed breaking|=/B unreserved 1 added risky")]
    [InlineData("A = 0; B = 1;", "A = 0; reserved 1;", "=/B enum-value B removed breaking")]
    [InlineData("A = 0;", "A = 0; B = 1;", "=/B enum-value B added risky")]
    [InlineData("A = 0;", "A = 0; B = 1 [deprecated = true];", "=/B enum-value B added risky")]
    [InlineData("A = 0; B = 1;", "A = 0; C = 1;", "=/B renamed C added risky")]
    [InlineData("A = 0; B = 1;", "A = 0; B = 2;", "=/B renumbered 1 → 2 added breaking")]
    [InlineData("A = 0; B = -1;", "A = 0; B = 0x7fffffff;", "=/B renumbered -1 → 2147483647 added breaking")]
    [InlineData("A = 0; B = 1;", "A = 0; B = 1 [deprecated = true];", "=/B obsolete  added compatible")]
    [InlineData("A = 0; reserved -5 to -3;", "A = 0; reserved -4;", " unreserved -5 added risky| unreserved -3 added risky")]
    [InlineData("A = 0; reserved 5 to max;", "A = 0; B = 2147483647;", "=/B enum-value B added risky| reused B = 2147483647 added breaking| unreserved 5 to 2147483646 added risky")]
    [InlineData("option allow_alias = true; A = 0; B = 1; C = 1;", "option allow_alias = true; A = 0; C = 1;", "=/B enum-value B removed breaking")]
    [InlineData("A = 0;", "option deprecated = true; A = 0;", " obsolete  added compatible")]
    [InlineData("option allow_alias = true; A = 0; B = 1; C = 1;", "A = 0;", "=/B enum-value B removed breaking|=/C enum-value C removed breaking|=/B unreserved 1 added risky|=/C unreserved 1 added risky")]
    [InlineData("A = 0; B = 1;", "option allow_alias = true; A = 0; C = 1; D = 1;", "=/B renamed C added risky|=/D enum-value D added risky")]
    public void The_values_of_an_enumeration_are_compared(string was, string becomes, string expected)
    {
        static string Of(string values) => Head + "message Shared { } message Out { Kind kind = 1; } enum Kind { " + values + " }";

        Assert.Equal(expected.Split('|').Select(change => "ENUM Kind/received" + (change[0] == ' ' ? "" : "/") + change).Order(), Changes(Of(was), Of(becomes)).Order());
    }

    [Theory]
    [InlineData("rpc Do (In) returns (Out);", "rpc Do (stream In) returns (Out);", "METHOD Do/sent stream  added breaking")]
    [InlineData("rpc Do (In) returns (stream Out);", "rpc Do (In) returns (Out);", "METHOD Do/received stream  removed breaking")]
    [InlineData("rpc Do (In) returns (Out);", "rpc Do (In) returns (Out) { option deprecated = true; };", "METHOD Do obsolete  added compatible")]
    [InlineData("rpc Do (In) returns (Out); rpc Undo (Out) returns (In);", "rpc Do (In) returns (Out); rpc Undo (In) returns (In);", "METHOD Undo/sent exchanged Out → In added breaking")]
    [InlineData("rpc Do (In) returns (Out);", "rpc Do (google.protobuf.Empty) returns (Out);", "METHOD Do/sent exchanged In → google.protobuf.Empty added breaking")]
    [InlineData("rpc Do (In) returns (Out);", "rpc Do (In) returns (Out); rpc Undo (Alone) returns (Alone);", "METHOD Undo operation  added compatible")]
    [InlineData("rpc Do (In) returns (Out); rpc Undo (Alone) returns (stream Alone);", "rpc Do (In) returns (Out);", "METHOD Undo operation  removed breaking")]
    public void The_methods_are_compared(string was, string becomes, string expected)
    {
        static string Of(string methods) => "syntax = \"proto3\"; package a.v1; service S { " + methods + " } message In { string a = 1; } message Out { string a = 1; } message Alone { string a = 1; }";

        Assert.Equal([expected], Changes(Of(was), Of(becomes)));
    }

    [Fact]
    public void A_message_renamed_is_the_same_message_wherever_it_is_used()
    {
        static string Of(string name, string number) => $"syntax = \"proto3\"; package a.v1; service S {{ rpc Do ({name}) returns (Out); }} message {name} {{ string a = {number}; {name} next = 9; }} message Out {{ repeated {name} all = 1; map<string, {name}> named = 2; }}";

        Assert.Equal(["MESSAGE In/both renamed Input added risky"], Changes(Of("In", "1"), Of("Input", "1")));
        Assert.Equal(["MESSAGE In/both/a renumbered 1 → 2 added breaking", "MESSAGE In/both renamed Input added risky"], Changes(Of("In", "1"), Of("Input", "2")));
    }

    [Fact]
    public void An_enumeration_renamed_is_the_same_one_and_a_message_never_becomes_one()
    {
        static string Of(string field, string declared) => Head + "message Shared { } message Out { " + field + " = 1; } " + declared;

        Assert.Equal(["ENUM Kind/received renamed Sort added risky"], Changes(Of("Kind k", "enum Kind { A = 0; }"), Of("Sort k", "enum Sort { A = 0; }")));
        Assert.Equal(["MESSAGE Out/received/k retyped Kind → Kind added breaking"], Changes(Of("Kind k", "enum Kind { A = 0; }"), Of("Kind k", "message Kind { }")));
        Assert.Equal(["MESSAGE Out/received/k retyped Kind → Sort added breaking"], Changes(Of("Kind k", "enum Kind { A = 0; }"), Of("Sort k", "message Sort { }")));
    }

    [Fact]
    public void A_type_split_in_two_is_one_of_them_renamed_and_the_other_another_type()
    {
        static string Of(string fields, string declared) => Head + "message Shared { } message Out { " + fields + " } " + declared;

        Assert.Equal(
            ["MESSAGE A/received renamed B added risky", "MESSAGE Out/received/y retyped A → C added breaking"],
            Changes(Of("A x = 1; A y = 2;", "message A { }"), Of("B x = 1; C y = 2;", "message B { } message C { }")).Order());
    }

    [Fact]
    public void Two_types_merged_in_one_leave_one_of_them_renamed_and_the_other_replaced()
    {
        static string Of(string fields, string declared) => Head + "message Shared { } message Out { " + fields + " } " + declared;

        Assert.Equal(
            ["MESSAGE A/received renamed C added risky", "MESSAGE Out/received/y retyped B → A added breaking"],
            Changes(Of("A x = 1; B y = 2;", "message A { } message B { }"), Of("C x = 1; C y = 2;", "message C { }")).Order());
    }

    [Fact]
    public void A_type_replaced_by_one_the_former_version_knows_is_another_type() => Assert.Equal(
        ["MESSAGE Out/received/f retyped Shared → In added breaking"],
        Changes(Out("Shared f = 1;"), Out("In f = 1;")));

    [Fact]
    public void A_message_the_client_only_sent_is_still_judged_as_sent_once_a_new_field_answers_it()
    {
        static string Of(string fields, string answered) => "syntax = \"proto3\"; package a.v1; service S { rpc Do (In) returns (Out); } message In { Kind kind = 1; " + fields + " } enum Kind { A = 0; } message Out { " + answered + " }";

        Assert.Equal(["MESSAGE Out/received/in field  added compatible", "MESSAGE In/sent/a renumbered 2 → 3 added breaking"], [.. Changes(Of("string a = 2;", ""), Of("string a = 3;", "In in = 1;")).Reverse()]);
        Assert.Equal(["MESSAGE In/sent/a renumbered 2 → 3 added breaking"], Changes(Of("string a = 2;", ""), Of("string a = 3;", "")));
    }

    [Fact]
    public void A_value_the_client_only_sends_may_be_added()
    {
        static string Of(string values) => "syntax = \"proto3\"; package a.v1; service S { rpc Do (In) returns (Out); } message In { Kind kind = 1; } enum Kind { A = 0; " + values + " } message Out { }";

        Assert.Equal(["ENUM Kind/sent/=/B enum-value B added compatible"], Changes(Of(""), Of("B = 1;")));
    }

    [Theory]
    [InlineData("optional string a = 1;", "required string a = 1;", "a required  added compatible|a presence  removed risky")]
    [InlineData("required string a = 1;", "optional string a = 1;", "a required  removed breaking|a presence  added risky")]
    [InlineData("optional string a = 1;", "optional string a = 1; required string b = 2;", "b field  added compatible")]
    public void A_required_field_of_proto2_is_compared(string was, string becomes, string expected) => Assert.Equal(
        expected.Split('|').Select(change => "MESSAGE Out/received/" + change).Order(),
        Changes(Out(was).Replace("proto3", "proto2", StringComparison.Ordinal), Out(becomes).Replace("proto3", "proto2", StringComparison.Ordinal)).Order());

    [Fact]
    public void A_required_field_added_to_what_the_client_sends_breaks_it()
    {
        static string Of(string fields) => "package a.v1; service S { rpc Do (In) returns (Out); } message In { " + fields + " } message Out { }";

        Assert.Equal(["MESSAGE In/sent/b field  added breaking"], Changes(Of("optional string a = 1;"), Of("optional string a = 1; required string b = 2;")));
    }

    // The requests of the former clients and the answers they read are both judged: the worst verdict is that of the message.
    [Theory]
    [InlineData("optional string a = 1;", "optional string a = 1; required string b = 2;", "MESSAGE Both/both/b field  added breaking")]
    [InlineData("optional string a = 1;", "required string a = 1;", "MESSAGE Both/both/a required  added breaking|MESSAGE Both/both/a presence  removed risky")]
    [InlineData("required string a = 1;", "optional string a = 1;", "MESSAGE Both/both/a required  removed breaking|MESSAGE Both/both/a presence  added risky")]
    [InlineData("optional string a = 1;", "optional string a = 1; optional string b = 2;", "MESSAGE Both/both/b field  added compatible")]
    public void A_message_both_sent_and_received_is_judged_by_the_worst_of_its_two_uses(string was, string becomes, string expected)
    {
        static string Of(string fields) => "package a.v1; service S { rpc Do (Both) returns (Both); } message Both { " + fields + " }";

        Assert.Equal(expected.Split('|').Order(), Changes(Of(was), Of(becomes)).Order());
    }

    [Fact]
    public void A_value_added_to_an_enumeration_both_sent_and_received_is_risky()
    {
        static string Of(string values) => "package a.v1; service S { rpc Do (Both) returns (Both); } message Both { optional Kind kind = 1; } enum Kind { A = 0; " + values + " }";

        Assert.Equal(["ENUM Kind/both/=/B enum-value B added risky"], Changes(Of(""), Of("B = 1;")));
    }

    // Only what the clients of the version in force do can break: no request of theirs holds a message they only received.
    [Theory]
    [InlineData("rpc Do (In) returns (M);", "MESSAGE M/received/b field  added compatible")]
    [InlineData("rpc Do (M) returns (In);", "MESSAGE M/sent/b field  added breaking")]
    public void A_message_a_new_method_uses_the_other_way_is_judged_by_its_former_use(string method, string expected)
    {
        static string Of(string methods, string fields) => "package a.v1; service S { " + methods + " } message In { } message M { optional string a = 1; " + fields + " }";

        Assert.Equal([expected, "METHOD New operation  added compatible"], Changes(Of(method, ""), Of(method + " rpc New (M) returns (M);", "required string b = 2;")).Order());
    }

    [Fact]
    public void A_type_leads_back_to_every_method_that_uses_it()
    {
        static string Of(string number) => "syntax = \"proto3\"; package a.v1; service S { rpc Do (In) returns (Out); rpc Undo (Out) returns (Out); rpc Other (Out) returns (Out); } message In { Deep deep = 1; } message Deep { map<string, Leaf> leaves = 1; } message Leaf { string a = "
            + number + "; Deep back = 9; } message Out { }";

        var reached = Assert.Single(Compared(Text(Of("1")), Text(Of("2"))).Reached);

        Assert.Equal(("MESSAGE Leaf", "METHOD Do"), (reached.Type, Assert.Single(reached.Operations)));
    }

    [Fact]
    public void A_type_no_file_declares_is_told_once_whatever_uses_it()
    {
        static string Of(string type) => Head + "message Shared { b.v1.Lost lost = 1; repeated b.v1.Lost all = 2; } message Out { " + type + " x = 1; }";

        var compared = Compared(Text(Of("string")), Text(Of("bytes")));

        Assert.Equal(("MESSAGE b.v1.Lost", "sent", "undeclared"), Assert.Single(compared.NotCompared.Select(place => (place.Operation, place.Part, place.Kind))));
        Assert.Single(compared.Changes);
    }

    [Fact]
    public void The_same_service_in_the_package_of_the_next_version_names_its_types_alike()
    {
        const string Next = "syntax = \"proto3\"; package a.b.v2; service S { rpc Do (.a.b.v2.In) returns (In.Out); } message In { b.v2.In.Out f = 1; message Out { v2.In x = 1; } }";

        Assert.Empty(ContractCompatibilityViews.Classify(ProposedGraphQlPass.Shapes(), new GrpcContractText("a.b.v1.S", [Next.Replace("v2", "v1", StringComparison.Ordinal)]).Text(), new GrpcContractText("a.b.v2.S", [Next]).Text()).Changes);
    }

    private static IReadOnlyList<string> OfField(string was, string becomes) => Changes(Out(was + " f = 1;"), Out(becomes + " f = 1;"));

    private static string Out(string fields) => Head + "message Shared { string name = 1; } enum Color { RED = 0; } enum Shape { ROUND = 0; } message Out { " + fields + " Color color = 100; Shape shape = 101; }";

    private static string Text(string proto) => new GrpcContractText("a.v1.S", [proto]).Text();

    private static ContractCompatibilityViewModel Compared(string current, string proposed)
    {
        var compared = ContractCompatibilityViews.Classify(ProposedGraphQlPass.Shapes(), current, proposed);
        Assert.NotEqual(ContractCompatibilityViewModel.Unavailable, compared.Compatibility);
        return compared;
    }

    private static IReadOnlyList<string> Changes(string was, string becomes) =>
        [.. Compared(Text(was), Text(becomes)).Changes.Select(change => $"{string.Join('/', [change.Operation, .. change.Part.Length == 0 ? (string[])[] : [change.Part], .. change.Location])} {change.Kind} {change.Value} {change.Sign} {change.Verdict}")];
}
