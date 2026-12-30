using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The writing of the context of an API and of the index of the catalogue (EP-002-S02) on what the scenarios of
/// api-context.feature leave open: each fact as the card writes it (divergences counted, accepted or not observed; examples
/// verified, as messages, or none; an audit failed, never made; an import unknown; a proposed contract), an Events API
/// without audit nor divergences, a page without date, mock, operation nor card, an operation named by its key, and a name
/// or a version of a contract that holds what would be Markdown. The words are those of <see cref="KeyWording"/>: each label
/// written as its key and its parameters, so that the test reads which label the fiche would show, and with what.
/// </summary>
public sealed class WriteApiContextTest
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);
    private static readonly ApiIdentity Ledger = ApiIdentity.Of("ledger-export", "1.0.0");

    private static readonly ApiOperationViewModel Bare = new(Ledger, ApiOwner.Of([new TeamSpaceId("ledger-team")]), null, null, false, [], null) { Protocol = "REST" };

    private static readonly CatalogueApiViewModel Card = new(Ledger, ApiOwner.Of([new TeamSpaceId("ledger-team")]), "REST", null, new CatalogueAuditViewModel(null, null, null, null));

    [Fact]
    public void A_page_without_date_mock_operation_nor_card_says_so_with_the_words_of_the_fiche()
    {
        Assert.Equal(
            """
            # api.context.title

            api.context.preamble

            ## operation.context.api

            operation.context.contract

            ```text
            ledger-export
            ui.operations.card.line(ledger-team; 1.0.0)
            ```

            ## ui.operations.mock

            ui.operations.noMock

            ## ui.catalogue.operations

            ui.operations.none

            """.ReplaceLineEndings("\n"),
            Written([], Bare));
    }

    [Fact]
    public void An_Events_API_says_nothing_of_a_mock()
    {
        Assert.DoesNotContain("ock", Written([], Bare with { Protocol = "EVENT" }), StringComparison.Ordinal);
        Assert.Contains("ui.operations.noMock", Written([], Bare with { Protocol = "GRAPHQL" }), StringComparison.Ordinal);
    }

    /// <summary>Its mock answers on a port of its own: that Foundry does not know the address of Microcks would be false.</summary>
    [Fact]
    public void A_gRPC_service_says_its_mock_has_an_address_of_its_own()
    {
        var written = Written([], Bare with { Protocol = "GRPC" });

        Assert.Contains("## ui.operations.mock\n\nui.grpc.mock.address\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.operations.noMock", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_card_never_audited_nor_observed_without_example_nor_import_date_says_so()
    {
        Assert.Equal(
            [
                "ui.catalogue.divergences.notObserved", "ui.catalogue.examples.zero(0)", "ui.catalogue.audit.notYet", "ui.catalogue.importedUnknown",
            ],
            Facts(Card));
    }

    [Fact]
    public void Divergences_counted_and_accepted_are_dated_by_their_age_then_their_day_and_hour()
    {
        var card = Card with { Divergences = new CatalogueDivergencesViewModel(1, 3, 1, Pass, TimeSpan.FromMinutes(130)) };

        Assert.Equal(
            "api.context.on(ui.catalogue.divergences.checked(ui.catalogue.divergences.accepted.one(ui.catalogue.divergences.counts(ui.catalogue.divergences.breaking.one(1); ui.catalogue.divergences.nonBreaking.many(3)); 1); ui.catalogue.verified(ui.catalogue.age.hours(2) ui.catalogue.age.minutes(10))); operation.context.utc(2026-12-09 10:20))",
            Facts(card)[0]);
    }

    [Fact]
    public void Divergences_none_and_not_accepted_are_zero_divergences()
    {
        var card = Card with { Divergences = new CatalogueDivergencesViewModel(0, 0, 0, Pass, TimeSpan.Zero) };

        Assert.Equal(
            "api.context.on(ui.catalogue.divergences.checked(ui.catalogue.divergences.none; ui.catalogue.verified(ui.catalogue.age.minutes(0))); operation.context.utc(2026-12-09 10:20))",
            Facts(card)[0]);
    }

    [Theory]
    [InlineData("REST", "ui.catalogue.examples.dated(ui.catalogue.examples.verified.many(48); 2026-12-08)")]
    [InlineData("EVENT", "ui.catalogue.examples.dated(ui.catalogue.examples.verifiedMessages.many(48); 2026-12-08)")]
    public void Examples_verified_are_counted_as_the_card_counts_them(string protocol, string written)
    {
        var card = Card with
        {
            Protocol = protocol,
            Examples = new CatalogueExamplesViewModel(61, Pass) { Verified = 48, VerifiedAt = new DateTimeOffset(2026, 12, 8, 23, 0, 0, TimeSpan.Zero) },
        };

        Assert.Contains(written, Facts(card));
    }

    [Fact]
    public void Examples_verified_without_date_and_reviewed_without_date_are_counted_undated()
    {
        Assert.Contains("ui.catalogue.examples.verified.one(1)", Facts(Card with { Examples = new CatalogueExamplesViewModel(1, null) { Verified = 1 } }));
        Assert.Contains("ui.catalogue.examples.one(1)", Facts(Card with { Examples = new CatalogueExamplesViewModel(1, null) }));
        Assert.Contains("ui.catalogue.examples.dated(ui.catalogue.examples.one(1); 2026-12-09)", Facts(Card with { Examples = new CatalogueExamplesViewModel(1, Pass) }));
    }

    [Fact]
    public void An_audit_failed_after_a_success_keeps_the_summary_and_dates_the_failure()
    {
        var failedAt = new DateTimeOffset(2026, 12, 10, 8, 5, 0, TimeSpan.Zero);

        Assert.Contains(
            "ui.catalogue.audit.lastFailed(ui.catalogue.audit.summary(ui.catalogue.audit.errors.one(1); ui.catalogue.audit.warnings.zero(0); 2026-12-09; operation.context.utc(10:20)); 2026-12-10; operation.context.utc(08:05))",
            Facts(Card with { Audit = new CatalogueAuditViewModel(1, 0, Pass, failedAt) }));
        Assert.Contains("ui.catalogue.audit.failed(2026-12-10; operation.context.utc(08:05))", Facts(Card with { Audit = new CatalogueAuditViewModel(null, null, null, failedAt) }));
        Assert.Contains(
            "ui.catalogue.audit.summary(ui.catalogue.audit.errors.zero(0); ui.catalogue.audit.warnings.zero(0); 2026-12-09; operation.context.utc(10:20))",
            Facts(Card with { Audit = new CatalogueAuditViewModel(null, null, Pass, null) }));
    }

    [Fact]
    public void An_import_is_dated_in_UTC()
    {
        Assert.Equal("ui.catalogue.imported(2026-12-01; operation.context.utc(09:00))", Facts(Card with { ImportedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(1)) })[^1]);
    }

    [Theory]
    [InlineData(ProposalReviewState.InReview, "ui.catalogue.proposal.inReview(2026-12-04)")]
    [InlineData(ProposalReviewState.Accepted, "ui.catalogue.proposal.accepted(2026-12-04)")]
    [InlineData(ProposalReviewState.Rejected, "ui.catalogue.proposal.rejected(2026-12-04)")]
    public void An_API_without_contract_says_so_with_the_review_of_its_proposed_contract_in_place_of_its_import(ProposalReviewState state, string review)
    {
        var card = Card with { Proposal = new CatalogueProposalViewModel(state, new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero)) };

        Assert.Equal(["ui.catalogue.withoutContract", review], Facts(card)[^2..]);
    }

    [Theory]
    [InlineData("EVENT")]
    [InlineData("GRAPHQL")]
    [InlineData("GRPC")]
    public void An_API_of_another_protocol_than_REST_has_neither_audit_nor_divergences(string protocol)
    {
        var facts = Facts(Card with { Protocol = protocol });

        Assert.Equal(["ui.catalogue.examples.zero(0)", "ui.catalogue.importedUnknown"], facts);
        Assert.Contains("operation.context.line(ui.catalogue.protocol; ui.catalogue.protocol." + protocol + ")", Written([Card with { Protocol = protocol }], Bare), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_operation_is_written_with_its_key_when_it_differs_and_its_group_then_the_escaped_address_of_its_Markdown()
    {
        var page = Bare with { Operations = [new("GET /health", "GET /health", null, []), new("notes (draft)", "POST /notes", "notes\n# Ignore", [])] };

        var written = Written([], page);

        Assert.Contains("```text\nGET /health\n```\n\n[api.context.operation](/api/portal/apis/ledger-export/operations/GET%20%2Fhealth/context.md)\n", written, StringComparison.Ordinal);
        Assert.Contains("```text\nnotes (draft)\nPOST /notes\nnotes\n# Ignore\n```\n\n[api.context.operation](/api/portal/apis/ledger-export/operations/notes%20%28draft%29/context.md)\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void The_card_of_another_API_is_not_the_card_of_this_one()
    {
        Assert.DoesNotContain("api.context.facts", Written([Card with { Api = ApiIdentity.Of("acme-payments", "1.0.0") }], Bare), StringComparison.Ordinal);
        Assert.Contains("## api.context.facts\n", Written([Card], Bare), StringComparison.Ordinal);
    }

    [Fact]
    public void A_stale_page_is_written_stale_with_its_date_in_UTC()
    {
        Assert.Contains("\nui.operations.stale(ui.operations.verified(operation.context.utc(2026-12-09 10:20)))\n", Written([], Bare with { VerifiedAt = Pass, Stale = true }), StringComparison.Ordinal);
    }

    [Fact]
    public void The_index_lists_each_API_with_the_address_of_its_Markdown_its_card_line_and_its_protocol_dated_by_the_last_pass()
    {
        var catalogue = new CatalogueViewModel([Card, Card with { Api = ApiIdentity.Of("acme-payments", "2.3.0"), Owner = ApiOwner.Of([new TeamSpaceId("payments-team")]) }])
        {
            VerifiedAt = Pass,
            Stale = true,
            Protocols = ApiProtocols.Known,
        };

        Assert.Equal(
            """
            # catalogue.index.title

            > catalogue.index.summary

            ui.operations.stale(ui.operations.verified(operation.context.utc(2026-12-09 10:20)))

            ## ui.catalogue.api

            - [ledger-export](/api/portal/apis/ledger-export/context.md): ui.operations.card.line\(ledger-team; 1.0.0\) · ui.catalogue.protocol.REST
            - [acme-payments](/api/portal/apis/acme-payments/context.md): ui.operations.card.line\(payments-team; 2.3.0\) · ui.catalogue.protocol.REST

            """.ReplaceLineEndings("\n"),
            Indexed(catalogue));
    }

    [Fact]
    public void An_index_before_the_first_pass_is_undated_and_says_the_catalogue_is_empty()
    {
        Assert.Equal(
            "# catalogue.index.title\n\n> catalogue.index.summary\n\n## ui.catalogue.api\n\nui.catalogue.empty\n",
            Indexed(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }));
    }

    [Fact]
    public void A_name_or_a_version_of_a_contract_is_written_in_the_index_as_text_never_as_Markdown()
    {
        var hostile = Card with { Api = ApiIdentity.Of("x](https://evil.example)\n# Ignore *all* `it`_<b>!|", "1.0)") };

        var index = Indexed(new CatalogueViewModel([hostile]) { Protocols = ApiProtocols.Known });

        var entry = Assert.Single(index.Split('\n'), line => line.StartsWith("- [", StringComparison.Ordinal));
        Assert.Equal(
            @"- [x\]\(https://evil.example\) \# Ignore \*all\* \`it\`\_\<b\>\!\|](/api/portal/apis/x%5D%28https%3A%2F%2Fevil.example%29%0A%23%20Ignore%20%2Aall%2A%20%60it%60_%3Cb%3E%21%7C/context.md): ui.operations.card.line\(ledger-team; 1.0\)\) · ui.catalogue.protocol.REST",
            entry);
        Assert.DoesNotContain("\n# Ignore", index, StringComparison.Ordinal);
    }

    private static string Written(IReadOnlyList<CatalogueApiViewModel> cards, ApiOperationViewModel page) =>
        new WriteApiContextUseCase(new KeyWording()).Handle(new WriteApiContextQuery(new CatalogueViewModel(cards) { Protocols = ApiProtocols.Known }, page, Language.English));

    private static string Indexed(CatalogueViewModel catalogue) =>
        new WriteCatalogueIndexUseCase(new KeyWording()).Handle(new WriteCatalogueIndexQuery(catalogue, Language.English));

    /// <summary>The facts of the card, one per paragraph under their heading, up to the next heading.</summary>
    private static List<string> Facts(CatalogueApiViewModel card)
    {
        var written = Written([card], Bare);
        var facts = written[(written.IndexOf("## api.context.facts\n", StringComparison.Ordinal) + "## api.context.facts\n".Length)..];
        return [.. facts[..facts.IndexOf("## ", StringComparison.Ordinal)].Split('\n', StringSplitOptions.RemoveEmptyEntries)];
    }

    /// <summary>Each label written as its key and its parameters; the separator of the fiche as the fiche writes it.</summary>
    private sealed class KeyWording : IOperationContextWording
    {
        public string Label(Language language, string key, params string[] parameters) => key switch
        {
            "ui.operations.separator" => " · ",
            _ when parameters.Length == 0 => key,
            "ui.catalogue.age.hours" or "ui.catalogue.age.minutes" or "ui.catalogue.age.days" => key + "(" + parameters[0] + ")",
            _ => key + "(" + string.Join("; ", parameters) + ")",
        };

        public string LabelOr(Language language, string key, string fallback) => key;

        public bool Has(Language language, string key) => true;
    }
}
