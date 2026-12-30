using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The writing of the context of an operation (EP-002-S01) on what the scenarios of operation-context.feature leave open:
/// the page without date, mock, field or example, each type and rule the page writes, each kind of example, and a text of
/// the contract that holds runs of backticks or line breaks of any kind. The words are those of <see cref="KeyWording"/>:
/// each label written as its key and its parameters, so that the test reads which label the page would show, and with what.
/// </summary>
public sealed class WriteOperationContextTest
{
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);
    private static readonly CatalogueFieldType Text = new("string", null, null, null);

    private static readonly ApiOperationViewModel Bare = new(
        ApiIdentity.Of("ledger-export", "1.0.0"), ApiOwner.Common(), null, null, false, [], new OperationPageViewModel("GET /entries", "GET /entries", null, []))
    { Protocol = "REST" };

    [Fact]
    public void A_page_without_date_mock_field_nor_example_says_so_with_the_words_of_the_page()
    {
        Assert.Equal(
            """
            # operation.context.title

            operation.context.preamble

            ## operation.context.api

            operation.context.contract

            ```text
            ledger-export
            ui.operations.card.line(ui.catalogue.owner.common; 1.0.0)
            ```

            ## ui.operations.mock

            ui.operations.noMock

            ## operation.context.operation

            operation.context.contract

            ```text
            GET /entries
            ```

            ## operation.context.fields

            ui.operations.noField

            ## ui.operations.examples

            ui.operations.examples.none

            """.ReplaceLineEndings("\n"),
            Write(Bare));
    }

    [Fact]
    public void An_operation_of_an_Events_API_says_nothing_of_a_mock()
    {
        var context = Write(Bare with { Protocol = "EVENT" });

        Assert.DoesNotContain("ock", context, StringComparison.Ordinal);
        Assert.Contains("## operation.context.operation", context, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_method_of_a_gRPC_service_says_where_its_messages_are_never_that_it_has_no_field(bool downloadable)
    {
        var context = Write(Bare with { Protocol = "GRPC", Downloadable = downloadable, Operation = new OperationPageViewModel("CreateRefund", "CreateRefund", null, []) });

        Assert.Contains("## ui.operations.mock\n\nui.grpc.mock.address\n", context, StringComparison.Ordinal);
        Assert.Contains("## operation.context.operation\n\noperation.context.contract\n\n```text\nCreateRefund\n```\n\ngrpc.context.unread\n", context, StringComparison.Ordinal);
        Assert.Equal(downloadable, context.Contains("[ui.api.contract.download](/api/portal/apis/ledger-export/contract)", StringComparison.Ordinal));
        Assert.DoesNotContain("ui.operations.noField", context, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.operations.examples", context, StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_of_an_API_alone_has_its_card_its_date_stale_and_its_mock_but_no_operation()
    {
        var page = Bare with
        {
            Owner = ApiOwner.Unknown(),
            MockAddress = "https://microcks.acme.internal/rest/ledger-export/1.0.0",
            VerifiedAt = new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.FromHours(1)),
            Stale = true,
            Operation = null,
        };

        var context = Write(page);

        Assert.Contains("ui.operations.card.line(ui.catalogue.owner.unknown; 1.0.0)\n", context, StringComparison.Ordinal);
        Assert.Contains("\nui.operations.stale(ui.operations.verified(operation.context.utc(2026-11-02 09:00)))\n", context, StringComparison.Ordinal);
        Assert.Contains("```text\nhttps://microcks.acme.internal/rest/ledger-export/1.0.0\n```", context, StringComparison.Ordinal);
        Assert.DoesNotContain("operation.context.operation", context, StringComparison.Ordinal);
        Assert.EndsWith("```\n", context, StringComparison.Ordinal);
    }

    [Fact]
    public void The_operation_names_its_key_when_it_differs_and_its_group_and_the_card_its_teams()
    {
        var page = Bare with
        {
            Owner = ApiOwner.Of([new TeamSpaceId("payments-team"), new TeamSpaceId("claims-team")]),
            Operation = new OperationPageViewModel("refunds.create", "POST /refunds", "remboursements", []),
        };

        var context = Write(page);

        Assert.Contains("ui.operations.card.line(claims-team, payments-team; 1.0.0)", context, StringComparison.Ordinal);
        Assert.Contains("```text\nrefunds.create\nPOST /refunds\nremboursements\n```", context, StringComparison.Ordinal);
    }

    public static TheoryData<string, CatalogueFieldType, string> Types => new()
    {
        { "a kind the page names", new("boolean", null, null, null), "ui.operations.type.boolean" },
        { "a text", new("string", null, null, null), "ui.operations.type.string" },
        { "a whole number", new("integer", null, null, null), "ui.operations.type.integer" },
        { "a number", new("number", null, null, null), "ui.operations.type.number" },
        { "an object", new("object", null, null, null), "ui.operations.type.object" },
        { "no kind", new(null, null, null, null), "ui.operations.type.unknown" },
        { "a kind the page does not name", new("file", null, null, null), "ui.operations.type.unknown" },
        { "an array of a kind the page names", new("array", "integer", null, null), "ui.operations.type.array.integer" },
        { "an array of another kind", new("array", "file", null, null), "ui.operations.type.array" },
        { "an array of no kind", new("array", null, null, null), "ui.operations.type.array" },
        { "a unit, then a format", new("integer", null, "int64", "centimes"), "ui.operations.type.format(ui.operations.type.unit(ui.operations.type.integer; centimes); int64)" },
    };

    [Theory]
    [MemberData(nameof(Types))]
    public void Each_type_is_written_as_the_page_writes_it(string kind, CatalogueFieldType type, string written)
    {
        Assert.NotEmpty(kind);
        Assert.Equal(Line("ui.operations.type", written), Field(new CatalogueField("x", "body", type, true, NoRule))[1]);
    }

    public static TheoryData<string, CatalogueFieldRules, string> Rules => new()
    {
        { "two bounds included", NoRule with { Minimum = new("1", false), Maximum = new("99999999", false) }, "ui.operations.rule.between(1; 99,999,999)" },
        { "a lower bound excluded", NoRule with { Minimum = new("0", true), Maximum = new("10", false) }, "ui.operations.rule.above(0) · ui.operations.rule.atMost(10)" },
        { "an upper bound excluded", NoRule with { Minimum = new("-1234.50", false), Maximum = new("1e3", true) }, "ui.operations.rule.atLeast(-1,234.50) · ui.operations.rule.below(1e3)" },
        { "values", NoRule with { Values = ["EUR", "USD"] }, "ui.operations.rule.values(EUR, USD)" },
        { "lengths", NoRule with { MinLength = 2, MaxLength = 1000 }, "ui.operations.rule.length.between(2; 1000)" },
        { "a least length", NoRule with { MinLength = 3 }, "ui.operations.rule.length.atLeast(3)" },
        { "a most length", NoRule with { MaxLength = 140 }, "ui.operations.rule.length.atMost(140)" },
        { "a pattern", NoRule with { Pattern = "^[A-Z]{3}$" }, "ui.operations.rule.pattern(^[A-Z]{3}$)" },
        { "numbers of items", NoRule with { MinItems = 1, MaxItems = 5 }, "ui.operations.rule.items.between(1; 5)" },
        { "a least number of items", NoRule with { MinItems = 1 }, "ui.operations.rule.items.atLeast(1)" },
        { "a most number of items", NoRule with { MaxItems = 5 }, "ui.operations.rule.items.atMost(5)" },
    };

    [Theory]
    [MemberData(nameof(Rules))]
    public void Each_rule_follows_the_requirement_as_the_page_writes_it(string kind, CatalogueFieldRules rules, string written)
    {
        Assert.NotEmpty(kind);
        Assert.Equal(Line("ui.operations.rule", "ui.operations.optional · " + written), Field(new CatalogueField("x", "body", Text, false, rules))[2]);
    }

    // EP-001-S11 with EP-002-S01 (Q2): the traffic counted, as the page says it, dated in UTC, never an alert.
    [Fact]
    public void An_observed_operation_says_its_calls_and_those_of_each_field_its_counts_cover_and_the_card_its_operations_observed()
    {
        var counted = new DateTimeOffset(2026, 12, 9, 9, 30, 0, TimeSpan.FromHours(1));
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Fields = [new CatalogueField("paymentId", "path", Text, true, NoRule), new CatalogueField("amount", "body", Text, true, NoRule),
                    new CatalogueField("items[].sku", "body", Text, false, NoRule)],
                Traffic = new OperationTrafficViewModel(true, 1284, counted, TimeSpan.FromMinutes(130), false, [new("amount", 1102)]),
            },
            Traffic = new ApiTrafficViewModel(12, 14, counted, TimeSpan.FromMinutes(130), false),
        };

        var context = Write(page);

        Assert.Contains("\n\nui.operations.traffic.dated(ui.operations.traffic.card.many(12; 14); operation.context.utc(2026-12-09 08:30); "
            + "ui.catalogue.age.hours(2) ui.catalogue.age.minutes(10))\n\n## ui.operations.mock", context, StringComparison.Ordinal);
        Assert.Contains("## operation.context.fields\n\nui.operations.traffic.dated(ui.operations.traffic.observed.many(1,284); "
            + "operation.context.utc(2026-12-09 08:30); ui.catalogue.age.hours(2) ui.catalogue.age.minutes(10))\n\n", context, StringComparison.Ordinal);
        Assert.Contains(Line("ui.operations.traffic.column", "ui.operations.traffic.notCounted") + "\n```", context, StringComparison.Ordinal);
        Assert.Contains(Line("ui.operations.rule", "ui.operations.required") + "\n" + Line("ui.operations.traffic.column", "ui.operations.traffic.calls.many(1,102; 1,284)"),
            context, StringComparison.Ordinal);
        Assert.Equal(2, context.Split("ui.operations.traffic.notCounted").Length - 1);
    }

    [Theory]
    [InlineData(0, 1, "ui.operations.traffic.card.zero(0; 1)")]
    [InlineData(1, 1, "ui.operations.traffic.card.one(1; 1)")]
    [InlineData(2, 3, "ui.operations.traffic.card.many(2; 3)")]
    public void The_card_says_its_operations_observed_in_the_form_of_their_number(int observed, int operations, string written)
    {
        var context = Write(Bare with { Traffic = new ApiTrafficViewModel(observed, operations, DateTimeOffset.UnixEpoch, TimeSpan.Zero, false) });

        Assert.Contains("\nui.operations.traffic.dated(" + written + "; operation.context.utc(1970-01-01 00:00); ui.catalogue.age.minutes(0))\n", context, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(59, "ui.catalogue.age.minutes(59)")]
    [InlineData(60, "ui.catalogue.age.hours(1)")]
    [InlineData(24 * 60 + 5, "ui.catalogue.age.days(1)")]
    [InlineData(8 * 24 * 60 + 61, "ui.catalogue.age.days(8) ui.catalogue.age.hours(1)")]
    public void A_count_says_its_age_in_its_two_largest_units_as_the_page(int minutes, string age)
    {
        var context = Write(Bare with { Operation = Bare.Operation! with { Traffic = new OperationTrafficViewModel(true, 1, DateTimeOffset.UnixEpoch, TimeSpan.FromMinutes(minutes), false, []) } });

        Assert.Contains("ui.operations.traffic.observed.one(1); operation.context.utc(1970-01-01 00:00); " + age + ")\n", context, StringComparison.Ordinal);
    }

    [Fact]
    public void An_operation_nobody_called_says_so_dated_with_no_calls_of_its_fields_and_a_stale_count_says_ancienne()
    {
        var at = new DateTimeOffset(2026, 12, 1, 9, 10, 0, TimeSpan.Zero);
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Fields = [new CatalogueField("amount", "body", Text, true, NoRule)],
                Traffic = new OperationTrafficViewModel(false, 0, at, TimeSpan.FromDays(8), true, []),
            },
        };

        var context = Write(page);

        Assert.Contains("ui.operations.stale(ui.operations.traffic.dated(ui.operations.traffic.notObserved; operation.context.utc(2026-12-01 09:10); ui.catalogue.age.days(8)))",
            context, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.operations.traffic.column", context, StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_of_an_operation_called_once_says_its_calls_in_the_singular()
    {
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Fields = [new CatalogueField("amount", "body", Text, true, NoRule)],
                Traffic = new OperationTrafficViewModel(true, 1, DateTimeOffset.UnixEpoch, TimeSpan.Zero, false, [new("amount", 1)]),
            },
        };

        Assert.Contains(Line("ui.operations.traffic.column", "ui.operations.traffic.calls.one(1; 1)"), Write(page), StringComparison.Ordinal);
    }

    [Fact]
    public void A_field_sent_elsewhere_than_in_the_body_says_where()
    {
        Assert.Equal(
            [Line("ui.operations.field", "paymentId · ui.operations.place.path"), Line("ui.operations.type", "ui.operations.type.string"), Line("ui.operations.rule", "ui.operations.required")],
            Field(new CatalogueField("paymentId", "path", Text, true, NoRule)));
    }

    [Fact]
    public void A_place_Foundry_has_no_word_for_is_written_as_the_contract_writes_it()
    {
        Assert.Equal(
            Line("ui.operations.field", "filter · querystring-unheard-of"),
            Field(new CatalogueField("filter", "querystring-unheard-of", Text, false, NoRule))[0]);
    }

    [Fact]
    public void Each_example_is_written_as_the_page_writes_it_those_of_the_team_rule_apart()
    {
        var delivered = new DateTimeOffset(2026, 12, 8, 23, 30, 0, TimeSpan.FromHours(-2));
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Examples = new OperationExamplesViewModel(
                    [
                        new("trop-grand", "error", "422", "declared-error", ["technique", "dictionary"], "Inès Garnier", new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero), delivered),
                        new("sans-statut", "error", null, "unheard-of", [], "Inès Garnier", null, delivered),
                    ],
                    [new("partiel", "nominal", "201", "nominal", ["dictionary"], null, null, delivered)]),
            },
        };

        var context = Write(page);

        Assert.Contains(
            "```text\ntrop-grand\nui.operations.examples.error(422)\nui.operations.examples.technique(ui.technique.declared-error)\n"
            + "ui.operations.examples.provenance(ui.origin.kind.technique, ui.origin.kind.dictionary)\nui.operations.examples.reviewed\n"
            + "ui.operations.examples.reviewedBy(Inès Garnier; 2026-12-08)\n```", context, StringComparison.Ordinal);
        Assert.Contains(
            "```text\nsans-statut\nui.operations.examples.errorUnknown\nui.operations.examples.technique(unheard-of)\nui.operations.examples.noProvenance\n"
            + "ui.operations.examples.reviewed\nui.operations.examples.reviewedByUndated(Inès Garnier)\n```", context, StringComparison.Ordinal);
        Assert.Contains(
            "### ui.operations.examples.automaticTitle\n\noperation.context.contract\n\n```text\npartiel\nui.operations.examples.nominal\n"
            + "ui.operations.examples.technique(ui.technique.nominal)\nui.operations.examples.provenance(ui.origin.kind.dictionary)\n"
            + "ui.operations.examples.automatic\nui.operations.examples.delivered(2026-12-09)\n```\n", context, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.operations.examples.none", context, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reviewed_example_whose_reviewer_Foundry_does_not_know_names_none()
    {
        var delivered = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Examples = new OperationExamplesViewModel(
                    [
                        new("relu-date", "nominal", "201", "nominal", [], null, delivered, delivered),
                        new("relu-sans-date", "nominal", "201", "nominal", [], null, null, delivered),
                    ],
                    []),
            },
        };

        var context = Write(page);

        Assert.Contains("ui.operations.examples.reviewedBy(; 2026-12-08)\n```", context, StringComparison.Ordinal);
        Assert.Contains("ui.operations.examples.reviewedByUndated()\n```", context, StringComparison.Ordinal);
    }

    [Fact]
    public void The_description_of_the_operation_is_a_text_of_the_contract()
    {
        var context = Write(Bare with { Operation = Bare.Operation! with { Description = "Lists the entries.\nOnce a day." } });

        Assert.Contains("\n\noperation.context.description\n\noperation.context.contract\n\n```text\nLists the entries.\nOnce a day.\n```\n\n## operation.context.fields",
            context, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("422", "", "{}", "ui.operations.examples.emptyBody", "ui.operations.examples.response(422)", "{}")]
    [InlineData(null, "{\"a\":1}", null, "{\"a\":1}", "ui.operations.examples.responseUnknown", "ui.operations.examples.emptyBody")]
    public void A_reviewed_example_an_agent_may_read_gives_its_request_and_its_response_as_the_page_titles_them(
        string? status, string request, string? response, string writtenRequest, string title, string writtenResponse)
    {
        Assert.Contains(
            "ui.operations.examples.reviewedByUndated()\n```\n\nui.operations.examples.request\n\noperation.context.contract\n\n```text\n" + writtenRequest
            + "\n```\n\n" + title + "\n\noperation.context.contract\n\n```text\n" + writtenResponse + "\n```\n",
            Write(WithExample(true, new ExampleExchangeViewModel(request, status, response))), StringComparison.Ordinal);
    }

    [Fact]
    public void An_example_an_agent_may_not_read_says_it_is_withheld_and_one_without_exchange_says_nothing()
    {
        var withheld = Write(WithExample(false, new ExampleExchangeViewModel("SECRET-1", "201", "SECRET-2")));

        Assert.EndsWith("```\n\noperation.context.example.withheld\n", withheld, StringComparison.Ordinal);
        Assert.DoesNotContain("SECRET", withheld, StringComparison.Ordinal);
        Assert.EndsWith("ui.operations.examples.reviewedByUndated()\n```\n", Write(WithExample(false, null)), StringComparison.Ordinal);
    }

    // An example withheld, or without exchange, is no example cut: only those an agent may read are counted, whatever their place.
    [Fact]
    public void The_examples_cut_are_counted_once_after_the_last_and_those_withheld_keep_their_own_reason()
    {
        OperationExampleViewModel Example(string name, bool readable, int length) =>
            new(name, "nominal", "201", "nominal", [], null, null, DateTimeOffset.UnixEpoch) { Exchange = new("", "201", new string('x', length)), ReadableByAgents = readable };
        var page = Bare with
        {
            Operation = Bare.Operation! with
            {
                Examples = new OperationExamplesViewModel([Example("retenu", false, 50_000), Example("court", true, 3), Example("long", true, 50_000), Example("dernier", true, 3)], []),
            },
        };

        var context = Write(page);

        Assert.Equal(1, context.Split("operation.context.example.withheld").Length - 1);
        Assert.Equal(1, context.Split("ui.operations.examples.request").Length - 1);
        Assert.Contains("```text\nxxx\n```\n\noperation.context.contract\n\n```text\nlong\n", context, StringComparison.Ordinal);
        Assert.EndsWith("ui.operations.examples.reviewedByUndated()\n```\n\noperation.context.example.cut.many(2)\n", context, StringComparison.Ordinal);
    }

    private static ApiOperationViewModel WithExample(bool readable, ExampleExchangeViewModel? exchange) => Bare with
    {
        Operation = Bare.Operation! with
        {
            Examples = new OperationExamplesViewModel(
                [new("lu", "nominal", "201", "nominal", [], null, null, DateTimeOffset.UnixEpoch) { Exchange = exchange, ReadableByAgents = readable }], []),
        },
    };

    [Fact]
    public void The_fence_is_longer_than_the_longest_run_of_backticks_not_the_shortest()
    {
        var page = Bare with { Operation = new OperationPageViewModel("notes.create", "POST /notes", "``a`````b", []) };

        Assert.Contains("``````text\nnotes.create\nPOST /notes\n``a`````b\n``````\n", Write(page), StringComparison.Ordinal);
    }

    [Fact]
    public void A_text_of_the_contract_keeps_every_line_break_and_run_of_backticks_inside_a_longer_fence()
    {
        var page = Bare with { Operation = new OperationPageViewModel("notes.create", "POST /notes", "a\r\n`````\rb\nc", []) };

        Assert.Contains("``````text\nnotes.create\nPOST /notes\na\n`````\nb\nc\n``````\n", Write(page), StringComparison.Ordinal);
    }

    private static string Write(ApiOperationViewModel page) =>
        new WriteOperationContextUseCase(new KeyWording()).Handle(new WriteOperationContextQuery(page, Language.English));

    private static string Line(string label, string text) => $"operation.context.line({label}; {text})";

    /// <summary>The three lines of the block of the one field of an operation.</summary>
    private static string[] Field(CatalogueField field)
    {
        var context = Write(Bare with { Operation = Bare.Operation! with { Fields = [field] } });
        var start = context.IndexOf("```text\noperation.context.line(ui.operations.field", StringComparison.Ordinal) + "```text\n".Length;
        return context[start..context.IndexOf("\n```", start, StringComparison.Ordinal)].Split('\n');
    }

    /// <summary>
    /// Each label as its key, its parameters between parentheses; the grouping of thousands a comma, the decimal mark a dot;
    /// a technique has a label but those the test names <c>unheard-of</c>.
    /// </summary>
    private sealed class KeyWording : IOperationContextWording
    {
        public string Label(Language language, string key, params string[] parameters) => key switch
        {
            "ui.operations.number.group" => ",",
            "ui.operations.number.decimal" => ".",
            "ui.operations.separator" => " · ",
            _ when parameters.Length == 0 => key,
            _ => key + "(" + string.Join("; ", parameters) + ")",
        };

        public string LabelOr(Language language, string key, string fallback) => key.EndsWith("unheard-of", StringComparison.Ordinal) ? fallback : key;

        public bool Has(Language language, string key) => true;
    }
}
