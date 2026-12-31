using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The review routes of a proposal (EP-014-S04): the proposal JSON, each decision journaled, the refusals of the core with
/// their status. The host's format checks have no adapter yet: they fail closed, so that approval is refused.
/// </summary>
public sealed class ProposalReviewApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task A_proposal_reads_as_the_review_page_shows_it()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, proposal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(id, proposal.GetProperty("proposalId").GetString());
        Assert.Equal("Order API", proposal.GetProperty("apiName").GetString());
        Assert.Equal("1.3", proposal.GetProperty("apiVersion").GetString());
        Assert.Equal(Proposals.ExamplesPath, proposal.GetProperty("files")[0].GetProperty("path").GetString());
        Assert.Equal(2, proposal.GetProperty("pendingCount").GetInt32());
        Assert.False(proposal.GetProperty("approved").GetBoolean());
        Assert.Equal("confidence.origins v1", proposal.GetProperty("weights").GetString());
        var item = proposal.GetProperty("items")[0];
        Assert.Equal(("GET /orders/{id}", "nominal-1", "nominal", "pending"),
            (item.GetProperty("operation").GetString(), item.GetProperty("itemName").GetString(), item.GetProperty("technique").GetString(), item.GetProperty("decision").GetString()));
        var value = item.GetProperty("values")[0];
        Assert.Equal(("request.parameters.id", "42", "contract", "contract", "contract"),
            (value.GetProperty("path").GetString(), value.GetProperty("value").GetString(), value.GetProperty("origin").GetString(),
                value.GetProperty("originText").GetString(), value.GetProperty("kind").GetString()));
        Assert.Equal(JsonValueKind.Null, item.GetProperty("scenario").ValueKind);
        Assert.Equal(JsonValueKind.Null, item.GetProperty("observedCalls").ValueKind);
        Assert.Equal("contract", item.GetProperty("confidence").GetProperty("shares")[0].GetProperty("kind").GetString());
    }

    [Fact]
    public async Task Each_value_is_kinded_by_the_first_source_its_origin_starts_with_a_generator_s_otherwise()
    {
        var id = await Proposals.SeedWithOrigins(host.Services, ["contract", "dispatch key", "dictionary pastries", "memory customers", "gherkin orders.feature",
            "technique boundary-values", "arazzo order-flow", "reviewer", "microcks expression {{ uuid() }}", "ai claude", "traffic masked", "traffic", "faker"]);

        var (status, proposal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal(HttpStatusCode.OK, status);
        var values = proposal.GetProperty("items")[0].GetProperty("values").EnumerateArray().ToList();
        Assert.Equal(["contract", "dispatch", "dictionary", "memory", "gherkin", "technique", "arazzo", "reviewer", "expression", "ai", "masked", "traffic", "generator"],
            values.Select(value => value.GetProperty("kind").GetString()));
        // The text of an origin names what it points to: the dictionary, the generator.
        Assert.Contains("pastries", values[2].GetProperty("originText").GetString(), StringComparison.Ordinal);
        Assert.Contains("faker", values[12].GetProperty("originText").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_proposal_of_another_team_space_is_not_found()
    {
        var id = await Proposals.Seed(host.Services, "claims-team");

        var (status, refusal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task An_accepted_item_is_journaled_and_no_longer_pending()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, proposal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = Proposals.Nominal });
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(1, proposal.GetProperty("pendingCount").GetInt32());
        Assert.Equal("accepted", proposal.GetProperty("items")[0].GetProperty("decision").GetString());
        var entry = Assert.Single(journal.GetProperty("entries").EnumerateArray());
        Assert.Equal((id, "nominal-1", "accepted", "nadia"),
            (entry.GetProperty("proposalId").GetString(), entry.GetProperty("itemName").GetString(), entry.GetProperty("decision").GetString(), entry.GetProperty("reviewer").GetString()));
        Assert.EndsWith("Z", entry.GetProperty("decidedAt").GetString(), StringComparison.Ordinal);
        Assert.False(journal.GetProperty("automaticAcceptance").GetBoolean());
        Assert.False(journal.GetProperty("automaticMerge").GetBoolean());
    }

    [Fact]
    public async Task A_decision_without_its_item_is_a_bad_request_naming_what_it_lacks()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = " " });
        var (_, empty) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/reject", new { });

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["itemName"], refusal.GetProperty("parameters").Strings());
        Assert.Equal(["operation", "itemName"], empty.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task An_item_rejected_without_reason_is_journaled_with_none()
    {
        var id = await Proposals.Seed(host.Services);

        await Send(HttpMethod.Post, $"/api/proposals/{id}/items/reject", new { operation = Proposals.Operation, itemName = Proposals.Declared });
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal(string.Empty, Assert.Single(journal.GetProperty("entries").EnumerateArray()).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task A_caller_whose_identity_carries_no_name_decides_nothing_and_is_told_which_claim_it_lacks()
    {
        var id = await Proposals.Seed(host.Services);
        using var client = host.CreateClient();
        using var nameless = Proposals.Request(HttpMethod.Post, $"/api/proposals/{id}/items/accept", json: new { operation = Proposals.Operation, itemName = Proposals.Nominal });
        nameless.Headers.Add(TestIdentity.SubjectHeader, TestIdentity.NoName);

        var (status, refusal) = await Proposals.SendAsync(client, nameless);
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["preferred_username"], refusal.GetProperty("parameters").Strings());
        Assert.Empty(journal.GetProperty("entries").EnumerateArray());
    }

    [Fact]
    public async Task What_a_proposal_could_not_cover_is_explained_in_the_language_of_the_request()
    {
        var id = await Proposals.SeedWithGap(host.Services);

        var (_, proposal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        var gap = Assert.Single(proposal.GetProperty("uncovered").EnumerateArray());
        Assert.Equal(("no-constraint", "no constraint to vary"), (gap.GetProperty("reason").GetString(), gap.GetProperty("message").GetString()));
    }

    [Fact]
    public async Task An_unknown_item_is_not_found()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = "nominal-9" });

        Assert.Equal((HttpStatusCode.NotFound, "ReviewItemNotFound"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_rejected_item_keeps_its_reason_in_the_journal()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, proposal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/reject",
            new { operation = Proposals.Operation, itemName = Proposals.Declared, reason = "the 404 is not ours" });
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("rejected", proposal.GetProperty("items")[1].GetProperty("decision").GetString());
        Assert.Equal("the 404 is not ours", Assert.Single(journal.GetProperty("entries").EnumerateArray()).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Cancelling_an_acceptance_no_team_rule_made_is_refused()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/cancel-acceptance", new { operation = Proposals.Operation, itemName = Proposals.Nominal });

        Assert.Equal((HttpStatusCode.Conflict, "AutomaticAcceptanceNotFound"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_correction_without_value_is_a_bad_request_naming_what_it_lacks()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/correct",
            new { operation = Proposals.Operation, itemName = Proposals.Nominal, path = "request.parameters.id", value = " " });
        var (_, empty) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/correct", new { operation = Proposals.Operation, itemName = Proposals.Nominal, value = "" });

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["value"], refusal.GetProperty("parameters").Strings());
        Assert.Equal(["path", "value"], empty.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_correction_is_written_into_the_example_of_its_item_and_journaled()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, proposal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/correct",
            new { operation = Proposals.Operation, itemName = Proposals.Nominal, path = "request.parameters.id", value = "43" });
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");

        Assert.Equal(HttpStatusCode.OK, status);
        var content = proposal.GetProperty("files")[0].GetProperty("content").GetString();
        Assert.Contains("          id: 43\n", content, StringComparison.Ordinal);
        Assert.Contains("          id: 404\n", content, StringComparison.Ordinal);
        Assert.Equal("request.parameters.id: 42 → 43", Assert.Single(journal.GetProperty("entries").EnumerateArray()).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task A_correction_the_contract_refuses_is_refused_and_changes_nothing()
    {
        var id = await Proposals.SeedWithContract(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/correct",
            new { operation = Proposals.Operation, itemName = Proposals.Nominal, path = "request.parameters.id", value = "0" });
        var (_, journal) = await Send(HttpMethod.Get, $"/api/decisions?proposal={id}");
        var (_, proposal) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "CorrectedValueOutOfContract"), (status, Proposals.Refusal(refusal)));
        Assert.Contains("request.parameters.id", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Contains("below the minimum 1", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Empty(journal.GetProperty("entries").EnumerateArray());
        Assert.Contains("          id: 42\n", proposal.GetProperty("files")[0].GetProperty("content").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("7", true, null, null)]
    [InlineData("0", false, "BelowMinimum", "1")]
    [InlineData("many", false, "WrongType", "integer")]
    [InlineData("", false, "RequiredField", "")]
    public async Task A_value_typed_in_the_example_editor_is_held_against_the_contract(string value, bool conforms, string? reason, string? detail)
    {
        var id = await Proposals.SeedWithContract(host.Services);

        var (status, verdict) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/validation",
            new { operation = Proposals.Operation, itemName = Proposals.Nominal, path = "request.parameters.id", value });

        Assert.Equal((HttpStatusCode.OK, conforms), (status, verdict.GetProperty("conforms").GetBoolean()));
        Assert.Equal(
            reason is null ? [] : [(reason, detail)],
            verdict.GetProperty("findings").EnumerateArray().Select(finding => ((string?)finding.GetProperty("reason").GetString(), finding.GetProperty("detail").GetString())));
    }

    [Fact]
    public async Task A_value_typed_in_the_example_editor_is_told_what_the_contract_allows()
    {
        var id = await Proposals.SeedWithContract(host.Services);

        var (_, verdict) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/validation",
            new { operation = Proposals.Operation, itemName = Proposals.Nominal, path = "request.parameters.id", value = "0" });

        var finding = Assert.Single(verdict.GetProperty("findings").EnumerateArray());
        Assert.Equal(string.Empty, finding.GetProperty("location").GetString());
        Assert.Contains("1", finding.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_approval_with_pending_items_is_refused_naming_how_many()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/approval");

        Assert.Equal((HttpStatusCode.Conflict, "ApprovalRefused"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["2"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    [Fact]
    public async Task An_approval_the_checks_block_is_refused_naming_the_failed_check()
    {
        var id = await Proposals.Seed(host.Services);
        await AcceptBoth(id);

        var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/approval");

        Assert.Equal((HttpStatusCode.Conflict, "DeliveryBlocked"), (status, Proposals.Refusal(refusal)));
        // Each failed check with what it found is a parameter of its own, the detail listing them.
        var failed = refusal.GetProperty("parameters").Strings();
        Assert.Equal(3, failed.Length);
        Assert.Equal("Contract valid — no contract to check against", failed[0]);
        Assert.StartsWith("APIExamples valid against v1alpha1 — examples/order-api-1.3.examples.yaml: ", failed[1], StringComparison.Ordinal);
        Assert.Equal("delivery blocked: " + string.Join(" ; ", failed), refusal.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task The_archive_of_a_proposal_not_approved_is_unavailable()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Get, $"/api/proposals/{id}/archive");

        Assert.Equal((HttpStatusCode.Conflict, "ArchiveUnavailable"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_pull_request_description_reads_and_is_rewritten()
    {
        var id = await Proposals.Seed(host.Services);

        var (read, prepared) = await Send(HttpMethod.Get, $"/api/proposals/{id}/pull-request-description");
        var (written, edited) = await Send(HttpMethod.Put, $"/api/proposals/{id}/pull-request-description", new { title = "Order API examples", body = "Reviewed." });

        Assert.Equal(HttpStatusCode.OK, read);
        Assert.Equal("fr", prepared.GetProperty("language").GetString()); // payments-team's prLanguage, read from its team folder
        Assert.False(prepared.GetProperty("edited").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, written);
        Assert.Equal(("Order API examples", "Reviewed.", true),
            (edited.GetProperty("title").GetString(), edited.GetProperty("body").GetString(), edited.GetProperty("edited").GetBoolean()));
    }

    [Fact]
    public async Task A_pull_request_title_left_blank_is_refused()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, refusal) = await Send(HttpMethod.Put, $"/api/proposals/{id}/pull-request-description", new { title = " ", body = "Reviewed." });

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PullRequestTitleMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_preview_shows_each_file_and_change_with_the_checks()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, preview) = await Send(HttpMethod.Get, $"/api/proposals/{id}/preview");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("Order API 1.3", false), (preview.GetProperty("api").GetString(), preview.GetProperty("approved").GetBoolean()));
        Assert.Equal(Proposals.ExamplesPath, preview.GetProperty("files")[0].GetProperty("path").GetString());
        Assert.Equal("added", preview.GetProperty("files")[0].GetProperty("diff")[0].GetProperty("kind").GetString());
        Assert.Equal("COMPATIBLE", preview.GetProperty("changes")[0].GetProperty("severity").GetString());
        Assert.False(preview.GetProperty("checks").GetProperty("deliverable").GetBoolean());
    }

    [Fact]
    public async Task The_checks_name_each_check_in_the_request_s_language()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, verdict) = await Send(HttpMethod.Get, $"/api/proposals/{id}/checks");

        Assert.Equal(HttpStatusCode.OK, status);
        var checks = verdict.GetProperty("checks").EnumerateArray().ToList();
        Assert.Equal(["openapi-valid", "api-examples-v1alpha1", "operation-keys", "bodies-conform", "arazzo-1.1", "no-secret", "ai-file-flagged"],
            checks.Select(check => check.GetProperty("check").GetString()));
        Assert.Equal(("Contract valid", "failed"), (checks[0].GetProperty("name").GetString(), checks[0].GetProperty("outcome").GetString()));
        Assert.True(checks[0].GetProperty("findings")[0].GetProperty("fails").GetBoolean());
        Assert.Equal("passed", checks[5].GetProperty("outcome").GetString());
    }

    [Fact]
    public async Task Each_finding_of_the_checks_is_told_in_words_not_by_its_code()
    {
        var id = await Proposals.Seed(host.Services);

        var (_, verdict) = await Send(HttpMethod.Get, $"/api/proposals/{id}/checks");

        var finding = verdict.GetProperty("checks")[0].GetProperty("findings")[0];
        Assert.False(string.IsNullOrWhiteSpace(finding.GetProperty("message").GetString()));
        Assert.NotEqual(finding.GetProperty("reason").GetString(), finding.GetProperty("message").GetString());
    }

    [Fact]
    public async Task The_checks_of_an_unknown_proposal_are_not_found()
    {
        var (status, refusal) = await Send(HttpMethod.Get, "/api/proposals/no-such-proposal/checks");

        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_open_proposals_count_what_waits_for_a_decision()
    {
        using var isolated = new FoundryHost();
        await Proposals.Seed(isolated.Services);
        await Proposals.Seed(isolated.Services);
        await Proposals.Seed(isolated.Services, "claims-team");

        using var client = isolated.CreateClient();
        var (status, summary) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/proposals/open"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((2, 4, 2, 0), (summary.GetProperty("openProposals").GetInt32(), summary.GetProperty("pendingItems").GetInt32(),
            summary.GetProperty("values").GetInt32(), summary.GetProperty("aiValues").GetInt32()));
    }

    [Fact]
    public async Task The_open_proposals_need_a_team_space()
    {
        using var client = host.CreateClient();
        var (status, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/proposals/open", "payments-team, claims-team"));

        Assert.Equal((HttpStatusCode.BadRequest, "TeamSpaceNotChosen"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_journal_of_the_team_space_lists_every_proposal_s_decisions_the_latest_first()
    {
        using var isolated = new FoundryHost();
        var first = await Proposals.Seed(isolated.Services);
        var second = await Proposals.Seed(isolated.Services);
        using var client = isolated.CreateClient();
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, $"/api/proposals/{first}/items/accept", json: new { operation = Proposals.Operation, itemName = Proposals.Nominal }));
        await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Post, $"/api/proposals/{second}/items/accept", json: new { operation = Proposals.Operation, itemName = Proposals.Nominal }));

        var (status, journal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/decisions"));
        var (_, others) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/decisions", "claims-team"));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal([second, first], journal.GetProperty("entries").EnumerateArray().Select(entry => entry.GetProperty("proposalId").GetString()));
        Assert.Empty(others.GetProperty("entries").EnumerateArray());
    }

    [Fact]
    public async Task The_coverage_counts_the_operations_techniques_and_scenarios_of_a_proposal()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, coverage) = await Send(HttpMethod.Get, $"/api/proposals/{id}/coverage");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["equivalence-partitions", "boundary-values", "nominal", "declared-error", "constraint-negative"],
            coverage.GetProperty("techniques").EnumerateArray().Select(technique => technique.GetProperty("technique").GetString()));
        Assert.Equal(0, coverage.GetProperty("scenarios").GetProperty("total").GetInt32());
        Assert.Equal(0, coverage.GetProperty("transitions").GetProperty("possible").GetInt32());
    }

    [Fact]
    public async Task The_coverage_of_a_proposal_designed_from_a_contract_counts_the_operations_of_that_contract()
    {
        var id = await Proposals.SeedWithContract(host.Services);

        var (status, coverage) = await Send(HttpMethod.Get, $"/api/proposals/{id}/coverage");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(1, coverage.GetProperty("operationCount").GetInt32());
        Assert.Equal([Proposals.Operation], coverage.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("operation").GetString()));
    }

    [Fact]
    public async Task The_coverage_of_an_unknown_proposal_is_not_found()
    {
        var (status, refusal) = await Send(HttpMethod.Get, "/api/proposals/no-such-proposal/coverage");

        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task No_automatic_merge_while_the_team_does_not_allow_it()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, merge) = await Send(HttpMethod.Get, $"/api/proposals/{id}/automatic-merge");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"allowed":false,"state":"none","address":null,"cause":null,"detail":null}""", merge.GetRawText());
    }

    [Fact]
    public async Task The_automatic_merge_of_an_unknown_proposal_is_not_found()
    {
        var (status, refusal) = await Send(HttpMethod.Get, "/api/proposals/no-such-proposal/automatic-merge");

        Assert.Equal((HttpStatusCode.NotFound, "ProposalNotFound"), (status, Proposals.Refusal(refusal)));
    }

    private async Task AcceptBoth(string id)
    {
        await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = Proposals.Nominal });
        await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", new { operation = Proposals.Operation, itemName = Proposals.Declared });
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, object? json = null)
    {
        using var client = host.CreateClient();
        return await Proposals.SendAsync(client, Proposals.Request(method, route, json: json));
    }
}
