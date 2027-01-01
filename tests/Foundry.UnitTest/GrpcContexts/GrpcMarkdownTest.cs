using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.ChannelContexts;

namespace Foundry.UnitTest.GrpcContexts;

/// <summary>The Markdown of a method of a gRPC service and of the list of them, by the keys of their labels: each line, and what is written when something is missing or too long.</summary>
public sealed class GrpcMarkdownTest
{
    private const string Rest = "ui.grpc.call";

    private static readonly ApiIdentity Things = ApiIdentity.Of("acme.v1.Things", "v1");
    private static readonly GrpcMethodDetailViewModel Bare = new(null, false, Flow(Message("A")), Flow(Message("B")), GrpcServing.Whole, null);
    private static readonly GrpcMockViewModel Silent = new(GrpcDispatch.Same, [], [], 0);

    [Fact]
    public void A_method_of_which_the_contract_says_the_least_is_written_whole() => Assert.Equal(
        "## operation.context.operation\n\nT\n\n```text\nGet\n```\n\nui.grpc.stream.none\n\n"
        + "## ui.grpc.sent\n\nT\n\n```text\nui.grpc.fieldsOf(A)\nf · grpc.context.number(1) · string · ui.grpc.rule.singular\n```\n\n"
        + "## ui.grpc.received\n\nT\n\n```text\nui.grpc.fieldsOf(B)\nf · grpc.context.number(1) · string · ui.grpc.rule.singular\n```\n\n"
        + "## ui.grpc.examples\n\nui.grpc.mock.whole\n\nui.grpc.examples.none\n\n"
        + "## ui.grpc.call\n\nui.grpc.call.none\n", Written(Bare, Silent));

    [Fact]
    public void What_the_contract_says_of_the_method_its_streams_and_the_missing_files_come_first()
    {
        var written = Written(Bare with { Description = "Un film", Deprecated = true, Sent = Bare.Sent with { Streamed = true }, MissingFiles = ["a.proto", "b.proto"] }, Silent);

        Assert.Contains(
            "operation.context.description\n\nT\n\n```text\nUn film\n```\n\nui.grpc.method.deprecated\n\nui.grpc.stream.sent\n\n"
            + "### ui.grpc.missing.title\n\nui.grpc.missing.text\n\nT\n\n```text\na.proto\nb.proto\n```\n\n## ui.grpc.sent.stream\n\n", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, false, "none")]
    [InlineData(true, false, "sent")]
    [InlineData(false, true, "received")]
    [InlineData(true, true, "both")]
    public void The_direction_of_the_streams_is_said_and_each_way_has_its_title(bool sent, bool received, string direction)
    {
        var written = Written(Bare with { Sent = Bare.Sent with { Streamed = sent }, Received = Bare.Received with { Streamed = received } }, Silent);

        Assert.Contains($"\nui.grpc.stream.{direction}\n", written, StringComparison.Ordinal);
        Assert.Contains(sent ? "## ui.grpc.sent.stream\n" : "## ui.grpc.sent\n", written, StringComparison.Ordinal);
        Assert.Contains(received ? "## ui.grpc.received.stream\n" : "## ui.grpc.received\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_holds_in_one_line_and_what_the_contract_says_of_it_follows_set_back()
    {
        var message = new GrpcMessageViewModel("A", "dit A", true,
        [
            new(1, "amount", "Money", GrpcTypeKind.Missing, GrpcLabel.Singular, null, null, "Le montant\nfaux · numéro 9", true),
            new(2_000, "labels", "string", GrpcTypeKind.Scalar, GrpcLabel.Map, "int32", null, null, false),
            new(3, "card", "Card", GrpcTypeKind.Message, GrpcLabel.OneOf, null, "un\ndeux", null, false),
        ], 2, ["4", "10 to 12"]);

        Assert.Contains(
            "```text\nui.grpc.fieldsOf(A) · ui.operations.meaning.deprecated\n  operation.context.line(ui.operations.meaning.description; dit A)\n"
            + "amount · ui.operations.meaning.deprecated · grpc.context.number(1) · Money · ui.grpc.rule.singular · ui.grpc.type.missing\n"
            + "  operation.context.line(ui.operations.meaning.description; Le montant\n    faux · numéro 9)\n"
            + "labels · grpc.context.number(2000) · string · ui.grpc.rule.map(int32)\n"
            + "card · grpc.context.number(3) · Card · ui.grpc.rule.oneOf(un deux)\n"
            + "ui.grpc.reserved(4, 10 to 12)\n```\n\nui.grpc.leftOut.fields(2)\n\n## ui.grpc.received", Written(Bare with { Sent = Flow(message) }, Silent), StringComparison.Ordinal);
    }

    [Fact]
    public void A_message_without_field_says_so() => Assert.Contains(
        "```text\nui.grpc.fieldsOf(A)\n```\n\nui.grpc.noField\n\n## ui.grpc.received", Written(Bare with { Sent = Flow(new GrpcMessageViewModel("A", null, false, [], 0, [])) }, Silent), StringComparison.Ordinal);

    [Theory]
    [InlineData(GrpcTypeKind.WellKnown, "wellKnown")]
    [InlineData(GrpcTypeKind.Missing, "missing")]
    public void A_type_no_file_of_the_service_gives_is_said_so(GrpcTypeKind kind, string label) => Assert.Contains(
        $"## ui.grpc.sent\n\nT\n\n```text\nui.grpc.{label}(google.Empty)\n```\n\n## ui.grpc.received", Written(Bare with { Sent = new("google.Empty", kind, false, [], 0) }, Silent), StringComparison.Ordinal);

    [Fact]
    public void A_message_both_ways_is_given_once_where_it_is_the_message_of_the_method_or_else_with_those_sent()
    {
        var written = Written(Bare with { Sent = Flow(Message("A"), Message("B"), Message("C")), Received = Flow(Message("B"), Message("A"), Message("C"), Message("D")) with { LeftOut = 7 } }, Silent);

        Assert.Equal(["A", "C", "B", "D"], Regex.Matches(written, "ui.grpc.fieldsOf\\((.)\\)").Select(match => match.Groups[1].Value));
        Assert.Contains("```text\noperation.context.type.elsewhere(B)\n```\n\n## ui.grpc.received", written, StringComparison.Ordinal);
        Assert.Contains("```text\noperation.context.type.elsewhere(A)\noperation.context.type.elsewhere(C)\n```\n\nui.grpc.leftOut.messages(7)\n\n## ui.grpc.examples", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_message_sent_and_received_is_given_with_what_is_sent()
    {
        var written = Written(Bare with { Received = Flow(Message("A")) }, Silent);

        Assert.Contains("## ui.grpc.received\n\nT\n\n```text\noperation.context.type.elsewhere(A)\n```\n\n## ui.grpc.examples", written, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(written, "^f · ", RegexOptions.Multiline));
    }

    [Fact]
    public void A_message_of_the_method_that_goes_both_ways_takes_its_room_once()
    {
        var message = Message("A") with { Fields = [.. Enumerable.Range(0, 160).Select(field => Field($"f{field}_{Text('n', 90)}", "string"))] };

        var written = Written(Bare with { Sent = Flow(message), Received = Flow(message) }, Silent);

        Assert.Contains("\nf159_", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_message_both_ways_that_is_not_that_of_the_method_takes_its_room_once()
    {
        var both = Message("B") with { Description = Text('b', 15_000) };

        var written = Written(Bare with { Sent = Flow(Message("A"), both), Received = Flow(Message("C"), both, Message("D") with { Description = Text('e', 15_000) }) }, Silent);

        Assert.Contains(Text('e', 15_000), written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_long_name_given_elsewhere_or_without_its_values_is_cut()
    {
        var message = Message(Text('m', 101));

        var written = Written(Bare with { Sent = Flow(message), Received = Flow(message), Enumerations = [new(Text('k', 101), Text('d', AgentAnswerCap.Most), false, [])] }, Silent);

        Assert.Contains($"\noperation.context.type.elsewhere({Text('m', 100)}…)\n", written, StringComparison.Ordinal);
        Assert.Contains($"\nui.grpc.valuesOf({Text('k', 100)}…)\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_name_of_the_contract_holds_in_one_line_wherever_it_is_written()
    {
        var message = Message("A\nmessage") with { Fields = [new(1, "a\nfield", "a\ntype", GrpcTypeKind.Scalar, GrpcLabel.Map, "a\nkey", null, null, false)] };

        var written = Written(
            Bare with
            {
                Sent = Flow(message),
                Received = Flow(message) with { Type = "a\nflow", Kind = GrpcTypeKind.Missing },
                Enumerations = [new("an\nenumeration", null, false, [new(0, "a\nvalue", null, false)])],
            },
            Silent);

        Assert.All(
            [
                "ui.grpc.fieldsOf(A message)", "a field · grpc.context.number(1) · a type · ui.grpc.rule.map(a key)", "operation.context.type.elsewhere(A message)",
                "ui.grpc.missing(a flow)", "ui.grpc.valuesOf(an enumeration)", "a value · grpc.context.number(0)",
            ],
            line => Assert.Contains($"\n{line}\n", written, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(GrpcServing.Whole, "whole")]
    [InlineData(GrpcServing.OneReceived, "oneReceived")]
    [InlineData(GrpcServing.OneSent, "oneSent")]
    [InlineData(GrpcServing.OneEachWay, "oneEachWay")]
    public void What_the_mock_serves_of_the_streams_is_said(GrpcServing serving, string said) =>
        Assert.Contains($"## ui.grpc.examples\n\nui.grpc.mock.{said}\n\n", Written(Bare with { Mock = serving }, Silent), StringComparison.Ordinal);

    [Theory]
    [InlineData(GrpcReading.Awaited, "awaited")]
    [InlineData(GrpcReading.Unreadable, "unreadable")]
    [InlineData(GrpcReading.Undescribed, "undescribed")]
    [InlineData(GrpcReading.TooLarge, "tooLarge")]
    public void Why_Foundry_shows_nothing_of_a_method_is_said(GrpcReading reading, string said) =>
        Assert.EndsWith($"```\n\nui.grpc.reading.{said}\n", Written(new GrpcMethodViewModel(Things, "Get", reading, null), false), StringComparison.Ordinal);

    [Fact]
    public void An_enumeration_gives_its_values_with_their_numbers()
    {
        var written = Written(Bare with { Enumerations = [new("Kind", "dit Kind", true, [new(-1, "OLD", "dit OLD", true), new(1_000, "NEW", null, false)])] }, Silent);

        Assert.Contains(
            "## ui.grpc.enumerations\n\nT\n\n```text\nui.grpc.valuesOf(Kind) · ui.operations.meaning.deprecated\n  operation.context.line(ui.operations.meaning.description; dit Kind)\n"
            + "OLD · ui.operations.meaning.deprecated · grpc.context.number(-1)\n  operation.context.line(ui.operations.meaning.description; dit OLD)\nNEW · grpc.context.number(1000)\n```\n\n## ui.grpc.examples", written, StringComparison.Ordinal);
    }

    [Fact]
    public void From_the_first_message_too_long_each_other_message_each_enumeration_no_main_message_names_and_each_example_is_named_alone()
    {
        var written = Written(
            Bare with
            {
                Sent = Flow(Message("A") with { Fields = [Field("f", "Main")] }, Message("C"), Message("Long") with { Description = Text('x', AgentAnswerCap.Most) }, Message("D")),
                Received = Flow(Message("B"), Message("E")),
                Enumerations = [new("Other", null, false, [new(0, "ZERO", null, false)]), new("Main", null, false, [new(0, "MAIN_ZERO", null, false)])],
            },
            Silent with { Examples = [Example("court"), Example("fermé") with { ReadableByAgents = false }] });

        Assert.Contains("ui.grpc.fieldsOf(C)\nf · grpc.context.number(1) · string · ui.grpc.rule.singular\n```\n\nT\n\n```text\nui.grpc.fieldsOf(Long)\nui.grpc.fieldsOf(D)\n```\n\ngrpc.context.messages.cut.many(2)\n\n## ui.grpc.received", written, StringComparison.Ordinal);
        Assert.Contains("```text\nui.grpc.fieldsOf(E)\n```\n\ngrpc.context.messages.cut.one(1)\n\n## ui.grpc.enumerations", written, StringComparison.Ordinal);
        Assert.Contains("ui.grpc.valuesOf(Main)\nMAIN_ZERO · grpc.context.number(0)\n```\n\nT\n\n```text\nui.grpc.valuesOf(Other)\n```\n\ngrpc.context.values.cut.one(1)\n\n## ui.grpc.examples", written, StringComparison.Ordinal);
        Assert.Contains("```text\ncourt\nui.channels.examples.notReviewed\nui.grpc.answered.itself\n```\n\nT\n\n```text\nfermé\n", written, StringComparison.Ordinal);
        Assert.Contains("operation.context.example.withheld\n\noperation.context.example.cut.one(1)\n\n## ui.grpc.call", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Fact]
    public void The_message_sent_leaves_the_one_received_half_of_the_room_when_it_needs_it()
    {
        static GrpcMessageViewModel Of(string name, int characters) => Message(name) with { Description = Text('d', characters) };

        var needed = Written(Bare with { Sent = Flow(Of("A", 25_000)), Received = Flow(Of("B", 30_000)) }, Silent);
        var spared = Written(Bare with { Sent = Flow(Of("A", 25_000)), Received = Flow(Of("B", 5_000)) }, Silent);
        var alone = Written(Bare with { Sent = Flow(Of("A", 35_000)), Received = new("google.Empty", GrpcTypeKind.WellKnown, false, [], 0) }, Silent);

        Assert.Contains("```text\nui.grpc.fieldsOf(A)\nf · grpc.context.number(1) · string · ui.grpc.rule.singular\n```\n\ngrpc.context.descriptions.cut\n\n", needed, StringComparison.Ordinal);
        Assert.Contains(Text('d', 30_000), needed, StringComparison.Ordinal);
        Assert.Contains(Text('d', 25_000), spared, StringComparison.Ordinal);
        Assert.Contains(Text('d', 5_000) + ")\nf · ", spared, StringComparison.Ordinal);
        Assert.Contains(Text('d', 35_000), alone, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("message")]
    [InlineData("field")]
    public void Descriptions_left_out_are_said_so_whatever_they_describe(string described)
    {
        var said = Text('d', AgentAnswerCap.Most);
        var message = new GrpcMessageViewModel("A", described == "message" ? said : null, false, [Field("f", "string") with { Description = described == "field" ? said : null }], 0, []);

        Assert.Contains(" · ui.grpc.rule.singular\n```\n\ngrpc.context.descriptions.cut\n\n## ui.grpc.received", Written(Bare with { Sent = Flow(message) }, Silent), StringComparison.Ordinal);
    }

    [Fact]
    public void A_main_message_still_too_long_keeps_the_start_of_what_it_reserves_then_loses_its_last_fields_and_nothing_it_does_not_have()
    {
        var reserved = Enumerable.Range(0, 5_000).Select(number => $"r{number:0000}").ToList();
        var fields = Enumerable.Range(0, 1_000).Select(field => Field($"f{field}_{Text('n', 90)}", "string")).ToList();
        var written = Written(Bare with { Sent = Flow(new GrpcMessageViewModel("A", "dit A", false, fields, 5, reserved)) }, Silent);
        var listed = Written(Bare with { Sent = Flow(Message("A") with { Reserved = reserved }) }, Silent);

        var given = Regex.Count(written, "^f\\d+_n+ · ", RegexOptions.Multiline);
        var start = string.Join(", ", reserved)[..500];
        Assert.Contains($"\nui.grpc.reserved({start}…)\n```\n\ngrpc.context.descriptions.cut\n\ngrpc.context.lists.cut\n\nui.grpc.leftOut.fields({1_005 - given})\n\n## ui.grpc.received", written, StringComparison.Ordinal);
        Assert.Contains($"\nf{given - 1}_", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, AgentAnswerCap.Most - 3_000, AgentAnswerCap.Most);
        Assert.Contains(string.Join(", ", reserved), listed, StringComparison.Ordinal);
        Assert.DoesNotContain("cut", listed, StringComparison.Ordinal);
    }

    [Fact]
    public void An_enumeration_a_main_message_names_loses_its_last_values_and_the_others_are_named_within_their_share()
    {
        var values = Enumerable.Range(0, 5_000).Select(value => new GrpcValueViewModel(value, "V" + value, null, false)).ToList();
        var others = Enumerable.Range(0, 1_000).Select(rank => new GrpcEnumerationViewModel("Other" + rank, null, false, values));
        var written = Written(Bare with { Sent = Flow(Message("A") with { Fields = [Field("f", "Main")] }), Enumerations = [.. others, new("Main", null, false, values)] }, Silent);

        var given = Regex.Count(written, "^V\\d+ · ", RegexOptions.Multiline);
        var named = Regex.Count(written, "^ui.grpc.valuesOf\\(Other", RegexOptions.Multiline);
        Assert.InRange(given, 100, 4_999);
        Assert.Contains($"```\n\ngrpc.context.values.leftOut({Grouped(5_000 - given)})\n\nT\n\n```text\nui.grpc.valuesOf(Other0)\n", written, StringComparison.Ordinal);
        Assert.InRange(named, 60, 80);
        Assert.Contains($"ui.grpc.valuesOf(Other{named - 1})\n```\n\ngrpc.context.values.cut.many(1000)\n\n## ui.grpc.examples", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Fact]
    public void Around_the_messages_an_answer_too_long_keeps_each_part_to_its_share()
    {
        var written = Written(
            Bare with { Description = Text('p', 30_000), MissingFiles = [.. Enumerable.Range(0, 500).Select(file => $"file{file}.proto")], Call = new(Text('v', 5_000), Text('q', 2_000)) },
            Silent with { Examples = [.. Enumerable.Range(0, 50).Select(example => Example($"e{example}_{Text('n', 200)}"))], LeftOut = 3 });

        Assert.Contains("\n" + Text('p', 2_000) + "…\n```\n\ngrpc.context.text.cut\n\nui.grpc.stream.none", written, StringComparison.Ordinal);
        Assert.Contains("…\n```\n\ngrpc.context.text.cut\n\n## ui.grpc.sent", written, StringComparison.Ordinal);
        Assert.Contains("ui.grpc.fieldsOf(A)\nf · ", written, StringComparison.Ordinal);
        var named = Regex.Count(written, "^e\\d+_", RegexOptions.Multiline);
        Assert.InRange(named, 15, 49);
        Assert.Contains($"\n\nui.channels.examples.leftOut.many({53 - named})\n\n## ui.grpc.call", written, StringComparison.Ordinal);
        Assert.EndsWith(Text('q', 2_000) + "\n```\n\noperation.context.call.cut\n", written, StringComparison.Ordinal);
        Assert.InRange(written.Length, 1, AgentAnswerCap.Most);
    }

    [Fact]
    public void An_answer_its_last_example_fills_stays_within_what_an_agent_reads_with_the_messages_named_as_given_elsewhere()
    {
        var both = Enumerable.Range('A', 20).Select(letter => Message(((char)letter).ToString())).ToArray();
        var page = new GrpcMethodViewModel(Things, "Get", GrpcReading.Read, Bare with { Sent = Flow(both), Received = Flow(both) });
        var beyond = Example("deux") with { Response = Text('r', AgentAnswerCap.Most) };

        var longest = Enumerable.Range(300, 100).Max(hundreds => InFrench(page with { Mock = Silent with { Examples = [Example("un") with { Response = Text('r', hundreds * 100) }, beyond] } }).Length);

        Assert.InRange(longest, AgentAnswerCap.Most - 3_000, AgentAnswerCap.Most);
    }

    [Fact]
    public void What_stands_around_the_messages_never_takes_the_room_of_the_fields_of_the_main_ones()
    {
        var written = Written(Bare with { Description = Text('p', 38_500) }, Silent);

        Assert.Contains("ui.grpc.fieldsOf(A)\nf · ", written, StringComparison.Ordinal);
        Assert.Contains("ui.grpc.fieldsOf(B)\nf · ", written, StringComparison.Ordinal);
        Assert.Contains("grpc.context.text.cut", written, StringComparison.Ordinal);
    }

    [Fact]
    public void The_long_names_of_the_messages_not_given_never_take_the_room_of_the_fields_of_the_main_ones()
    {
        GrpcMessageViewModel[] Others(char way) => [.. Enumerable.Range(0, 19).Select(rank => Message(way + Text('n', 1_100) + rank))];

        var written = Written(Bare with { Sent = Flow([Message("A"), .. Others('s')]), Received = Flow([Message("B"), .. Others('r')]) }, Silent);

        Assert.Contains("ui.grpc.fieldsOf(A)\nf · ", written, StringComparison.Ordinal);
        Assert.Contains("ui.grpc.fieldsOf(B)\nf · ", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(500, true, false)]
    [InlineData(501, true, true)]
    [InlineData(501, false, false)]
    public void The_fields_the_mock_compares_say_when_they_are_cut(int characters, bool answers, bool cut)
    {
        var written = Written(Bare, new(GrpcDispatch.Fields, [Text('c', characters)], answers ? [Example("un")] : [], 0));

        var choice = answers ? $"ui.grpc.dispatch.fields({Text('c', 500)}{(cut ? "…" : "")})" : "ui.grpc.examples.none";
        Assert.Contains($"```text\n{choice}\n```\n\n{(cut ? "grpc.context.text.cut\n\n" : "")}{(answers ? "T\n" : "## ui.grpc.call\n")}", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_contract_whose_names_are_all_the_longest_stays_within_what_an_agent_reads_and_keeps_fields_of_both_messages(bool shared)
    {
        var pad = Text('n', 490);
        CatalogueGrpcField Of(string name, int rank, string type) => new(name + rank + pad, rank + 1, type, "map") { Of = "sfixed64", Description = pad };
        CatalogueGrpcMessage Kept(string message, int rank) => new(
            $".{pad}.{message}{rank}", [.. Enumerable.Range(0, 30).Select(field => Of(message.ToLowerInvariant(), field, $".{pad}.{message}{field}")), Of("kind", 30, $".{pad}.Kind")])
        { Reserved = [.. Enumerable.Repeat(pad, 30)], Description = pad };
        var received = shared ? "A" : "B";
        var kept = new CatalogueGrpc(
            true, [new(pad, $".{pad}.A0", $".{pad}.{received}1") { Description = Text('d', 10_000), Deprecated = true }],
            [.. Enumerable.Range(0, 30).SelectMany(rank => new[] { Kept("A", rank), Kept("B", rank) })],
            [new($".{pad}.Kind", [.. Enumerable.Range(0, 100).Select(value => new CatalogueGrpcValue(pad + value, value))])])
        { MissingFiles = [.. Enumerable.Repeat(pad, 100)] };
        var page = GrpcMethodViewModel.Of(Things, pad, kept, null) with { Mock = new(GrpcDispatch.Fields, [.. Enumerable.Repeat(pad, 20)], [.. Enumerable.Range(0, 50).Select(rank => Example(rank + pad))], 0) };

        var written = Written(page, true);

        Assert.Equal(GrpcReading.Read, page.Reading);
        Assert.Matches("(?m)^a0n+ · ", written);
        Assert.Matches(shared ? "(?m)^a29n+ · |^a1n+ · " : "(?m)^b0n+ · ", written);
        Assert.InRange(written.Length, 10_000, AgentAnswerCap.Most);
    }

    [Fact]
    public void An_example_says_what_the_mock_answers_and_gives_the_texts_it_has()
    {
        var written = Written(Bare, new(GrpcDispatch.Fields, ["id", "pa\nge"],
        [
            Example("un\ndeux") with { Reviewed = true, Command = "grpcurl" },
            Example("autre") with { Answered = GrpcAnswered.Another, Given = "un\nfaux" },
            Example("erreur") with { Error = "NOT_FOUND", Response = "Absent" },
            Example("muet") with { Error = "INTERNAL", Response = "" },
        ], 2));

        const string Request = "ui.grpc.examples.request\n\nT\n\n```text\n{}\n```\n\n";
        Assert.Equal(
            "ui.grpc.mock.whole\n\nT\n\n```text\nui.grpc.dispatch.fields(id, pa ge)\n```\n\n"
            + "T\n\n```text\nun deux\nui.channels.examples.reviewed\nui.grpc.answered.itself\n```\n\n" + Request
            + "ui.grpc.examples.response\n\nT\n\n```text\nRép\n```\n\nui.grpc.examples.command\n\nT\n\n```text\ngrpcurl\n```\n\n"
            + "T\n\n```text\nautre\nui.channels.examples.notReviewed\nui.grpc.answered.another(un faux)\n```\n\n" + Request
            + "ui.grpc.examples.response\n\nT\n\n```text\nRép\n```\n\n"
            + "T\n\n```text\nerreur\nui.channels.examples.notReviewed\nui.grpc.answered.itself\n```\n\n" + Request
            + "ui.grpc.examples.error(NOT_FOUND)\n\nT\n\n```text\nAbsent\n```\n\n"
            + "T\n\n```text\nmuet\nui.channels.examples.notReviewed\nui.grpc.answered.itself\n```\n\n" + Request
            + "ui.grpc.examples.error.none(INTERNAL)\n\n"
            + "ui.channels.examples.leftOut.many(2)\n\n", written.Split("## ui.grpc.examples\n\n")[1].Split("## " + Rest)[0]);
    }

    [Fact]
    public void How_the_mock_chooses_is_said_without_a_field_and_when_nothing_is_known_yet()
    {
        Assert.Contains("ui.grpc.mock.whole\n\nui.grpc.dispatch.same\n\nT\n\n```text\nun\n", Written(Bare, Silent with { Examples = [Example("un")] }), StringComparison.Ordinal);
        Assert.Contains("ui.grpc.mock.whole\n\nui.grpc.dispatch.same\n\nui.channels.examples.leftOut.one\n\n", Written(Bare, Silent with { LeftOut = 1 }), StringComparison.Ordinal);
        Assert.Contains("ui.grpc.mock.whole\n\nui.grpc.examples.awaited\n\n## ui.grpc.call", Written(Bare, null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, true, "ui.grpc.call.text\n\nui.grpc.call.command\n\nT\n\n```text\ngrpcurl\n```\n\n")]
    [InlineData(true, true, "ui.grpc.call.text\n\nui.grpc.call.stream\n\nui.grpc.call.command\n\nT\n\n```text\ngrpcurl\n```\n\n")]
    [InlineData(false, false, "ui.grpc.call.empty\n\n")]
    public void The_call_gives_its_command_when_there_is_one_then_its_message(bool streamed, bool command, string said) => Assert.EndsWith(
        $"## ui.grpc.call\n\n{said}ui.grpc.call.message\n\nT\n\n```text\n{{}}\n```\n",
        Written(Bare with { Sent = Bare.Sent with { Streamed = streamed }, Call = new("{}", command ? "grpcurl" : null) }, Silent), StringComparison.Ordinal);

    [Fact]
    public void What_Foundry_could_not_read_is_said_and_the_examples_stay()
    {
        var unread = new GrpcMethodViewModel(Things, "Get", GrpcReading.TooLarge, null);

        Assert.Equal("## operation.context.operation\n\nT\n\n```text\nGet\n```\n\nui.grpc.reading.tooLarge\n", Written(unread, false));
        Assert.EndsWith("ui.grpc.reading.tooLarge\n\n## ui.grpc.examples\n\nui.grpc.examples.none\n", Written(unread with { Mock = Silent }, false), StringComparison.Ordinal);
        Assert.Contains("```\n\n[ui.api.contract.download](/api/portal/apis/acme.v1.Things/contract)\n\nui.grpc.reading.tooLarge\n", Written(unread, true), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, "ui.grpc.address.known")]
    [InlineData(true, "ui.grpc.address.tls")]
    public void The_address_of_the_mock_says_whether_it_is_encrypted(bool tls, string said) =>
        Assert.Equal($"{said}\n\nT\n\n```text\nmocks:443\n```\n\n", Address(new GrpcMethodViewModel(Things, "Get", GrpcReading.Read, Bare) { MockAddress = new("mocks:443", tls) }));

    [Theory]
    [InlineData("call", true)]
    [InlineData("example", true)]
    [InlineData("closed", false)]
    [InlineData("none", false)]
    [InlineData("unread", false)]
    public void An_unknown_address_says_how_to_give_it_to_a_command_when_the_answer_gives_one(string command, bool said)
    {
        var page = new GrpcMethodViewModel(Things, "Get", GrpcReading.Read, command == "unread" ? null : Bare with { Call = new("{}", command == "call" ? "grpcurl" : null) })
        {
            Mock = command == "unread" ? null : Silent with { Examples = [Example("un") with { Command = command is "example" or "closed" ? "grpcurl" : null, ReadableByAgents = command != "closed" }] },
        };

        Assert.Equal("ui.grpc.address.unknown\n\n" + (said ? "ui.grpc.address.variable\n\n" : ""), Address(page));
    }

    [Fact]
    public void The_list_says_what_the_contract_says_of_the_service_then_gives_each_method_then_the_files_to_find_elsewhere()
    {
        var listed = new GrpcMethodsViewModel(Things, GrpcReading.Read, Text('s', 2_001), true,
        [
            new("Get", "Un film\nFaux", true, new(false, true)),
            new("Long", Text('x', 201), false, null),
        ])
        { Imports = ["a.proto", "b.proto"] };

        Assert.Equal(
            $"operation.context.description\n\nT\n\n```text\n{Text('s', 2_000)}…\n```\n\ngrpc.context.text.cut\n\nui.grpc.service.deprecated\n\n### ui.grpc.methods\n\n"
            + "T\n\n```text\nGet\n  Un film\n  Faux\n```\n\nui.grpc.method.deprecated\n\nui.grpc.stream.received\n\n[api.context.operation](/api/portal/apis/acme.v1.Things/operations/Get/context.md)\n\n"
            + $"T\n\n```text\nLong\n  {Text('x', 200)}…\n```\n\n[api.context.operation](/api/portal/apis/acme.v1.Things/operations/Long/context.md)\n\n"
            + "### ui.grpc.imports\n\nui.grpc.imports.text\n\nT\n\n```text\na.proto\nb.proto\n```\n", List(listed));
    }

    [Fact]
    public void A_service_of_which_nothing_is_read_says_why_and_that_it_lists_none() =>
        Assert.Equal("ui.grpc.reading.awaited\n\n### ui.grpc.methods\n\nui.operations.none\n", List(new(Things, GrpcReading.Awaited, null, false, [])));

    [Theory]
    [InlineData("technique", true)]
    [InlineData("dictionary", false)]
    [InlineData(null, false)]
    public void An_example_is_open_to_an_agent_by_the_origins_of_its_delivery_and_never_without_one(string? origin, bool open)
    {
        var kept = new CatalogueGrpc(true, [], [], []) { Mocks = [new("Get", "same", [new("un", "{}", "{}", "itself")])] };
        var delivered = new DeliveredApiExample(new ExampleOfOperation(new OperationKey("Get"), "un"), new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", null), new ValueList<string>([origin ?? string.Empty])), new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", DateTimeOffset.UnixEpoch), DateTimeOffset.UnixEpoch), null)));
        var entry = new CatalogueEntry(new ServedApi(Things, ApiProtocol.Grpc), new ApiImport(ApiOwner.Common(), new ImportDate(null))).ExaminedAs(ApiExamples.Of(origin is null ? [] : [delivered]));

        Assert.Equal(open, Assert.Single(GrpcMockViewModel.Of(entry, "Get", kept, new(null, null))!.Examples).ReadableByAgents);
    }

    private static string Text(char letter, int count) => new(letter, count);

    private static string Grouped(int number) => new LabelKeys().Said(OperationContextWords.Count(number), Language.French);

    private static GrpcFlowViewModel Flow(params GrpcMessageViewModel[] messages) => new(messages[0].Name, GrpcTypeKind.Message, false, messages, 0);

    private static GrpcMessageViewModel Message(string name) => new(name, null, false, [Field("f", "string")], 0, []);

    private static GrpcFieldViewModel Field(string name, string type) => new(1, name, type, GrpcTypeKind.Scalar, GrpcLabel.Singular, null, null, null, false);

    private static GrpcExampleViewModel Example(string name) => new(name, "{}", "Rép", null, GrpcAnswered.Itself, null) { ReadableByAgents = true };

    private static string Written(GrpcMethodDetailViewModel detail, GrpcMockViewModel? mock) =>
        Written(new GrpcMethodViewModel(Things, "Get", GrpcReading.Read, detail) { Mock = mock }, false);

    /// <summary>What follows the card of the API and the address of its mock.</summary>
    private static string Written(GrpcMethodViewModel method, bool downloadable)
    {
        var text = Whole(method, downloadable);
        Assert.InRange(text.Length, 1, AgentAnswerCap.Most);
        return text[text.IndexOf("## operation.context.operation", StringComparison.Ordinal)..];
    }

    private static string Address(GrpcMethodViewModel method) => Whole(method, false).Split("## ui.operations.mock\n\n")[1].Split("## ")[0];

    private static string Whole(GrpcMethodViewModel method, bool downloadable) => Said(new LabelKeys(), method, downloadable);

    /// <summary>With the sentences of the page, longer than their keys.</summary>
    private static string InFrench(GrpcMethodViewModel method) => Said(new MessagesOperationContextWording(), method, false);

    private static string Said(IOperationContextWording wording, GrpcMethodViewModel method, bool downloadable)
    {
        var page = new ApiOperationViewModel(Things, ApiOwner.Common(), null, null, false, [], new OperationPageViewModel("Get", "Get", null, [])) { Protocol = "GRPC", Downloadable = downloadable };
        return new WriteOperationContextUseCase(wording).Handle(new WriteOperationContextQuery(page, Language.French) { Grpc = method });
    }

    /// <summary>What follows the title of the operations of the API.</summary>
    private static string List(GrpcMethodsViewModel listed)
    {
        var page = new ApiOperationViewModel(Things, ApiOwner.Of([new TeamSpaceId("films-team")]), null, null, false, [], null) { Protocol = "GRPC" };
        return new WriteApiContextUseCase(new LabelKeys())
            .Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French) { Grpc = listed })
            .Split("## ui.catalogue.operations\n\n")[1];
    }
}
