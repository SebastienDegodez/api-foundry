using Foundry.UnitTest.Authorization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Catalogue;

namespace Foundry.UnitTest.MigrationGuides;

/// <summary>
/// The guides the review of the owner team proposes beyond the scenarios of the story (FR-304, FR-410, Q2, Q3), entered
/// through <see cref="ReviewMigrationGuidesUseCase"/> on the document of the last pass and the requests kept beside the
/// operations: a breaking change no verified example illustrates gets a guide without calls; an operation removed, a call
/// before and none after; a member of the body or a query parameter, the call with and without it, nested members and the
/// query string of the example included; a change the call cannot show leaves it as it is; the body written as Kiota takes
/// it; a compatible change gets no guide; an API the last pass does not hold, no guide and no team.
/// </summary>
public sealed class MigrationGuidesTest
{
    private const string CreateRefund = "POST /payments/{paymentId}/refunds";
    private const string ListRefunds = "GET /payments/{paymentId}/refunds";
    private const string Example = "refunds de pay-7731";
    private const string Path = "/payments/pay-7731/refunds";
    private const string Refund = """{"amount":1250,"reason":"duplicate"}""";
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly DateTimeOffset At = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);

    private readonly KeptRequests requests = new();
    private readonly KeptReviews reviews = new();

    [Fact]
    public async Task A_breaking_change_no_verified_example_illustrates_gets_a_guide_without_calls()
    {
        var guide = Assert.Single(await GuidesAsync(ListRefunds, Change("request", "query.since", "required", "added"), ReplayOutcome.Failed, query: "since=2026-12-01"));

        Assert.Equal(("refunds.list", MigrationGuideViewModel.Proposed), (guide.Operation, guide.State));
        Assert.Null(guide.Calls);
    }

    [Fact]
    public async Task A_query_parameter_now_required_is_set_in_the_configuration_of_the_call_after_as_the_example_sets_it()
    {
        var guide = Assert.Single(await GuidesAsync(ListRefunds, Change("request", "query.since", "required", "added"), ReplayOutcome.Passed,
            query: "since=2026-12-01+09%3A00&expand"));

        Assert.Equal("await client.Payments[\"pay-7731\"].Refunds.GetAsync(config =>\n{\n    config.QueryParameters.Expand = \"\";\n});", guide.Calls?.Before);
        Assert.Equal(
            "await client.Payments[\"pay-7731\"].Refunds.GetAsync(config =>\n{\n    config.QueryParameters.Since = \"2026-12-01 09:00\";\n    config.QueryParameters.Expand = \"\";\n});",
            guide.Calls?.After);
    }

    [Fact]
    public async Task A_query_parameter_now_required_that_the_verified_example_does_not_set_gets_a_guide_without_calls()
    {
        var guide = Assert.Single(await GuidesAsync(ListRefunds, Change("request", "query.since", "required", "added"), ReplayOutcome.Passed, query: "expand=true"));

        Assert.Null(guide.Calls);
    }

    [Fact]
    public async Task An_operation_removed_gets_a_call_before_and_none_after()
    {
        var guide = Assert.Single(await GuidesAsync(ListRefunds, Change("operation", string.Empty, "operation", "removed"), ReplayOutcome.Passed));

        Assert.Equal((Example, "await client.Payments[\"pay-7731\"].Refunds.GetAsync();", null), (guide.Calls?.Example, guide.Calls?.Before, guide.Calls?.After));
    }

    [Theory]
    [InlineData("integer", null, "42", "42")]
    [InlineData("string", "date", "2026-12-21", "new global::Microsoft.Kiota.Abstractions.Date(2026, 12, 21)")]
    [InlineData("string", null, "caf%C3%A9", "\"café\"")]
    [InlineData("integer", null, "pay-7731", "\"pay-7731\"")]
    [InlineData("string", "date-time", "2026-12-21T10:05:00Z", "\"2026-12-21T10:05:00Z\"")]
    public async Task An_identifier_of_the_path_is_written_as_the_type_of_the_contract_and_as_a_text_when_it_is_not_of_that_type(
        string kind, string? format, string segment, string index)
    {
        requests.Type(ListRefunds, "paymentId", kind, format);

        Assert.Equal($"await client.Payments[{index}].Refunds.GetAsync();", await CallOfTheRemovedAsync("/payments/" + segment + "/refunds"));
    }

    [Theory]
    [InlineData(CreateRefund, "paymentId", "path")]
    [InlineData(ListRefunds, "paymentId", "query")]
    [InlineData(ListRefunds, "refundId", "path")]
    public async Task The_type_of_another_operation_another_place_or_another_parameter_leaves_the_identifier_a_text(string operation, string parameter, string place)
    {
        requests.Type(operation, parameter, "integer", null, place);

        Assert.Equal("await client.Payments[\"42\"].Refunds.GetAsync();", await CallOfTheRemovedAsync("/payments/42/refunds"));
    }

    [Fact]
    public async Task A_type_the_contract_combines_from_others_leaves_the_identifier_a_text_as_Kiota_does()
    {
        requests.Type(ListRefunds, "paymentId", "integer", null, combined: true);

        Assert.Equal("await client.Payments[\"42\"].Refunds.GetAsync();", await CallOfTheRemovedAsync("/payments/42/refunds"));
    }

    [Fact]
    public async Task A_path_of_the_example_that_does_not_follow_the_operation_leaves_the_identifier_unknown()
    {
        requests.Type(ListRefunds, "paymentId", "integer", null);

        Assert.Equal("await client.Payments[\"…\"].Refunds.GetAsync();", await CallOfTheRemovedAsync("/v2/payments/42/refunds"));
    }

    [Theory]
    [InlineData("string", "uuid", "7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a", "Guid.Parse(\"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\")")]
    [InlineData("string", "date", "2026-12-21", "new global::Microsoft.Kiota.Abstractions.Date(2026, 12, 21)")]
    [InlineData("string", "date-time", "2026-12-21T10:05:00Z", "DateTimeOffset.Parse(\"2026-12-21T10:05:00Z\")")]
    [InlineData(null, "DATE-TIME", "2026-12-21T10:05:00Z", "DateTimeOffset.Parse(\"2026-12-21T10:05:00Z\")")]
    [InlineData("string", "date-time", "tomorrow", "\"tomorrow\"")]
    [InlineData("integer", "date-time", "2026-12-21T10:05:00Z", "\"2026-12-21T10:05:00Z\"")]
    [InlineData("string", "uuid", "7B0A6C1E-3F52-4D18-9C40-1F2E3D4C5B6A", "Guid.Parse(\"7B0A6C1E-3F52-4D18-9C40-1F2E3D4C5B6A\")")]
    [InlineData("string", "uuid", "pay-7731", "\"pay-7731\"")]
    [InlineData("string", null, "café", "\"café\"")]
    [InlineData("string", "duration", "PT5M", "\"PT5M\"")]
    [InlineData("integer", null, "20", "20")]
    [InlineData("boolean", null, "true", "true")]
    public async Task A_query_parameter_is_written_as_the_type_of_the_contract_and_as_a_text_when_it_is_not_of_that_type(
        string? kind, string? format, string value, string written)
    {
        requests.Type(ListRefunds, "since", kind, format, "query");

        var guide = Assert.Single(await GuidesAsync(ListRefunds, Change("operation", string.Empty, "operation", "removed"), ReplayOutcome.Passed, query: "since=" + value));

        Assert.Equal("await client.Payments[\"pay-7731\"].Refunds.GetAsync(config =>\n{\n    config.QueryParameters.Since = " + written + ";\n});", guide.Calls?.Before);
    }

    [Theory]
    [InlineData("query", "}, config =>\n{\n    config.QueryParameters.Since = \"42\";")]
    [InlineData("body", "Since = Guid.Parse(\"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\"),")]
    public async Task A_combined_type_leaves_a_query_parameter_a_text_and_types_a_member_of_the_body_as_Kiota_does(string place, string written)
    {
        requests.Type(CreateRefund, "since", place == "query" ? "integer" : "string", place == "query" ? null : "uuid", place, combined: true);

        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change("201", "body.reason", "property", "removed"), ReplayOutcome.Passed,
            query: "since=42", body: """{"since":"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a"}"""));

        Assert.Contains(written, guide.Calls?.Before, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_members_of_the_body_are_written_as_the_types_of_the_contract_nested_ones_and_those_of_items_included()
    {
        requests.Type(CreateRefund, "paidAt", "string", "date-time", "body");
        requests.Type(CreateRefund, "customer.id", "string", "uuid", "body");
        requests.Type(CreateRefund, "lines[].day", "string", "date", "body");
        requests.Type(CreateRefund, "rate", "number", "decimal", "body");
        requests.Type(CreateRefund, "share", "number", "float", "body");
        requests.Type(CreateRefund, "amount", "number", null, "body");
        requests.Type(CreateRefund, "id", "string", "uuid", "query");

        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change("201", "body.reason", "property", "removed"), ReplayOutcome.Passed, body: """
            {"id":"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a","paidAt":"2026-12-21T10:05:00Z","customer":{"id":"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a"},"lines":[{"day":"2026-12-21"}],"rate":450.00,"share":0.10,"amount":12.5}
            """));

        Assert.Equal(Call(
            "Id = \"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\",",
            "PaidAt = DateTimeOffset.Parse(\"2026-12-21T10:05:00Z\"),",
            "Customer = new()",
            "{",
            "    Id = Guid.Parse(\"7b0a6c1e-3f52-4d18-9c40-1f2e3d4c5b6a\"),",
            "},",
            "Lines = new()",
            "{",
            "    new()",
            "    {",
            "        Day = new global::Microsoft.Kiota.Abstractions.Date(2026, 12, 21),",
            "    },",
            "},",
            "Rate = 450.00M,",
            "Share = 0.10F,",
            "Amount = 12.5,"), guide.Calls?.Before);
    }

    [Fact]
    public async Task A_member_of_the_body_removed_is_in_the_call_before_and_not_in_the_call_after()
    {
        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change("request", "body.reason", "property", "removed"), ReplayOutcome.Passed, body: Refund));

        Assert.Equal(Call("Amount = 1250,", "Reason = \"duplicate\","), guide.Calls?.Before);
        Assert.Equal(Call("Amount = 1250,"), guide.Calls?.After);
    }

    // The origins are kept, not a verdict: the rule of the examples (ExampleMakingTest) decides when an agent reads the guide.
    [Theory]
    [InlineData("traffic", "contract", true, false)]
    [InlineData("nominal", "dictionary", false, false)]
    [InlineData("nominal", "contract", false, true)]
    public void MigrationGuides_keep_the_origins_of_the_values_of_the_calls_and_whether_the_traffic_gave_them(string technique, string origin, bool fromTraffic, bool readable)
    {
        var delivered = Delivered(CreateRefund, ReplayOutcome.Passed);
        var guide = Illustrated(delivered with { Trace = delivered.Trace with { Making = new ExampleMaking(new ExampleAnswer(technique, "201"), [origin]) } });

        Assert.Equal((new OperationKey(CreateRefund), new GuideExample(Example, new GuideValues(fromTraffic, [origin]))), (guide.Subject.Change.Change.Operation.Key, guide.Calls!.Example));
        Assert.Equal(readable, guide.Calls.Example.Values.AreReadableByAgents());
    }

    // Microcks may still hold the request of an earlier delivery of this name, or one it held before the merge: the origins would be another's.
    [Theory]
    [InlineData(true, 1, true)]
    [InlineData(true, 0, false)]
    [InlineData(true, -1, false)]
    [InlineData(false, 1, false)]
    public void The_origins_are_kept_only_when_the_example_was_delivered_once_and_tested_since(bool once, int hoursAfterTheMerge, bool kept)
    {
        var (example, trace) = Delivered(CreateRefund, ReplayOutcome.Passed);
        var merged = At.AddDays(-2);
        var guide = Illustrated(new DeliveredApiExample(example, new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["contract"]),
            new ExampleProof(new ExampleEndorsement(trace.Endorsement.Reviewer, new ExampleDelivery(merged, once)), new ExampleReplay(ReplayOutcome.Passed, merged.AddHours(hoursAfterTheMerge))))));

        Assert.Equal(new GuideValues(false, kept ? ["contract"] : []), guide.Calls!.Example.Values);
        Assert.Equal(kept, guide.Calls.Example.Values.AreReadableByAgents());
    }

    // A guide accepted before Foundry kept whether the traffic gave its example: it may have.
    [Fact]
    public void No_agent_reads_the_calls_of_a_guide_whose_example_the_traffic_may_have_given() =>
        Assert.False(new GuideValues(null, ["contract"]).AreReadableByAgents());

    private static MigrationGuide Illustrated(DeliveredApiExample delivered) => Assert.Single(Domain.Catalogue.MigrationGuides.ProposedFor(
        Comparisons(CreateRefund, Change("request", "body.reason", "required", "added")), ApiExamples.Of([delivered]),
        ExampleCalls.Of([new ImportedExampleRequest(CreateRefund, Example, "POST", Path, string.Empty, new Dictionary<string, string>(), Refund)], null)));

    [Fact]
    public async Task A_member_nested_in_the_body_now_required_is_only_in_the_call_after_the_other_members_of_its_object_in_both()
    {
        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change("request", "body.customer.name", "required", "added"), ReplayOutcome.Passed,
            body: """{"amount":1250,"customer":{"id":"c-1","name":"Ada"}}"""));

        Assert.Equal(Call("Amount = 1250,", "Customer = new()", "{", "    Id = \"c-1\",", "},"), guide.Calls?.Before);
        Assert.Equal(Call("Amount = 1250,", "Customer = new()", "{", "    Id = \"c-1\",", "    Name = \"Ada\",", "},"), guide.Calls?.After);
    }

    [Theory]
    [InlineData("201", "body.reason", "property", "removed")]
    [InlineData("request", "header.Idempotency-Key", "required", "added")]
    [InlineData("request", "body.amount", "type", "changed")]
    [InlineData("request", "body", "required", "added")]
    public async Task A_breaking_change_the_call_does_not_write_leaves_it_as_it_is_before_and_after(string part, string location, string kind, string sign)
    {
        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change(part, location, kind, sign), ReplayOutcome.Passed, body: Refund));

        Assert.Equal((Call("Amount = 1250,", "Reason = \"duplicate\","), Call("Amount = 1250,", "Reason = \"duplicate\",")), (guide.Calls?.Before, guide.Calls?.After));
    }

    [Fact]
    public async Task The_body_is_written_as_Kiota_takes_it_texts_as_CSharp_literals_and_objects_and_lists_as_initializers()
    {
        var guide = Assert.Single(await GuidesAsync(CreateRefund, Change("201", "body.reason", "property", "removed"), ReplayOutcome.Passed,
            body: """{"amount":12.5,"paid":true,"note":null,"reason":"say \"hi\" \\ \n\r\t\u0001","tags":[],"lines":[{"sku":"A-1"}],"meta":{}}"""));

        Assert.Equal(Call(
            "Amount = 12.5,",
            "Paid = true,",
            "Note = null,",
            "Reason = \"say \\\"hi\\\" \\\\ \\n\\r\\t\\u0001\",",
            "Tags = new(),",
            "Lines = new()",
            "{",
            "    new()",
            "    {",
            "        Sku = \"A-1\",",
            "    },",
            "},",
            "Meta = new(),"), guide.Calls?.Before);
    }

    [Fact]
    public async Task A_compatible_change_gets_no_guide()
    {
        Assert.Empty(await GuidesAsync(ListRefunds, Change("request", "query.since", "parameter", "added", "compatible"), ReplayOutcome.Passed));
    }

    [Fact]
    public async Task The_identifier_of_a_guide_is_the_same_at_each_review()
    {
        var change = Change("operation", string.Empty, "operation", "removed");

        Assert.Equal(Assert.Single(await GuidesAsync(ListRefunds, change, ReplayOutcome.Passed)).Id, Assert.Single(await GuidesAsync(ListRefunds, change, ReplayOutcome.Passed)).Id);
    }

    [Fact]
    public async Task An_API_the_last_pass_does_not_hold_and_an_instance_before_its_first_pass_propose_no_guide_and_no_team()
    {
        var change = Change("operation", string.Empty, "operation", "removed");
        var held = Catalogue(ListRefunds, change, ReplayOutcome.Passed);

        var unknown = await new ReviewMigrationGuidesUseCase(held, requests, reviews, SignedInUser.MemberOf(PaymentsTeam.Value))
            .HandleAsync(new ReviewMigrationGuidesQuery(new ApiName("acme-orders")), CancellationToken.None);
        var beforeTheFirstPass = await new ReviewMigrationGuidesUseCase(new KeptCatalogue(), requests, reviews, SignedInUser.MemberOf(PaymentsTeam.Value))
            .HandleAsync(new ReviewMigrationGuidesQuery(AcmePayments), CancellationToken.None);

        Assert.All(new[] { unknown, beforeTheFirstPass }, review => Assert.Equal((null, 0), (review.Team, review.Guides.Count)));
    }

    [Fact]
    public async Task The_review_of_a_guide_no_comparison_proposes_is_refused()
    {
        var catalogue = Catalogue(ListRefunds, Change("operation", string.Empty, "operation", "removed"), ReplayOutcome.Passed);

        var refused = await Assert.ThrowsAsync<MigrationGuideNotFoundException>(() => new RejectMigrationGuideUseCase(catalogue, requests, reviews, TimeProvider.System, SignedInUser.MemberOf(PaymentsTeam.Value))
            .HandleAsync(new RejectMigrationGuideCommand(AcmePayments, new MigrationGuideId("0000000000000000")), CancellationToken.None));

        Assert.Equal("0000000000000000", refused.Guide);
    }

    /// <summary>The guides of payments-team's review, the example of this operation kept with this request.</summary>
    private async Task<IReadOnlyList<MigrationGuideViewModel>> GuidesAsync(
        string operation, OperationChange change, ReplayOutcome replay, string query = "", string body = "", string path = Path)
    {
        requests.Keep(new ImportedExampleRequest(operation, Example, operation.Split(' ')[0], path, query, new Dictionary<string, string>(), body));
        var review = await new ReviewMigrationGuidesUseCase(Catalogue(operation, change, replay), requests, reviews, SignedInUser.MemberOf(PaymentsTeam.Value))
            .HandleAsync(new ReviewMigrationGuidesQuery(AcmePayments), CancellationToken.None);
        return review.Guides;
    }

    /// <summary>The call before of the guide of refunds.list removed, its verified example sent to this path.</summary>
    private async Task<string?> CallOfTheRemovedAsync(string path) =>
        Assert.Single(await GuidesAsync(ListRefunds, Change("operation", string.Empty, "operation", "removed"), ReplayOutcome.Passed, path: path)).Calls?.Before;

    /// <summary>The call of refunds.create with a body of these lines, one member per line.</summary>
    private static string Call(params string[] members) =>
        "await client.Payments[\"pay-7731\"].Refunds.PostAsync(new()\n{\n" + string.Concat(members.Select(member => "    " + member + "\n")) + "});";

    private static OperationChange Change(string part, string location, string kind, string sign, string verdict = "breaking") => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location.Split('.', StringSplitOptions.RemoveEmptyEntries)]),
            new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)));

    /// <summary>The document of the last pass: acme-payments of payments-team, its example of this operation, and the comparison of the pull request n°42.</summary>
    private static KeptCatalogue Catalogue(string operation, OperationChange change, ReplayOutcome replay) => new(InternalCatalogue.Of(
        CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of(AcmePayments.Value, "2.4.1"), ApiProtocol.Rest),
                new ApiImport(ApiOwner.Of([PaymentsTeam]), new ImportDate(At.AddDays(-8))))
            .ExaminedAs(ApiExamples.Of([Delivered(operation, replay)]))], []),
        new CataloguePass(At, Comparisons(operation, change))));

    private static DeliveredApiExample Delivered(string operation, ReplayOutcome replay) => new(new ExampleOfOperation(new OperationKey(operation), Example), new ExampleTrace(
        new ExampleMaking(new ExampleAnswer("nominal", "200"), ["dictionary"]),
        new ExampleProof(new ExampleEndorsement(new ExampleReviewer("Inès", At.AddDays(-2)), new ExampleDelivery(At.AddDays(-2), true)), new ExampleReplay(replay, At.AddDays(-1)))));

    private static VersionComparisons Comparisons(string operation, OperationChange change) => VersionComparisons.Of([new VersionComparison(
        new ComparisonSubject(AcmePayments, new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")),
                new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(At), ChangedOperations.Of(
            [
                new ChangedOperation(new OperationName(new OperationKey(operation), new OperationId(operation == ListRefunds ? "refunds.list" : "refunds.create")),
                    new OperationChanges([change])),
            ]))))]);
}
