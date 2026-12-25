using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Masks = Foundry.Domain.Catalogue.PartnerMasks;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>
/// What the partners read of the breaking changes of an API (<see cref="OpenPart"/>, FR-609, FR-602, FR-607): a change whose
/// place, in the words of the classifier, is what a mask hides is not shown, nor one that would name it; the text and the code
/// of a guide are kept whole or left out whole.
/// </summary>
public sealed class OpenPartTest
{
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly OperationKey Payment = new("GET /payments/{id}");
    private static readonly DateTimeOffset Reviewed = new(2026, 12, 15, 23, 30, 0, TimeSpan.FromHours(-2));
    private static readonly InternalNames NoName = InternalNames.Of([], []);
    private static readonly CallPair Code = new("Amount = 1", "Amount = 1, Reason = RefundReason.Other");

    [Theory]
    // A field of the request or of a response, one under it, one of the items of an array, one of an alternative.
    [InlineData("body", "note", "request", "body/note")]
    [InlineData("body", "note", "request", "body/note/author")]
    [InlineData("query", "trace", "request", "query/trace")]
    // The contract in force moved it, and its mask followed it.
    [InlineData("query", "trace", "request", "header/trace")]
    [InlineData("body", "lines[].sku", "request", "body/lines/[]/sku")]
    [InlineData("body", "lines", "request", "body/lines/[]/sku")]
    [InlineData("body", "method.iban", "request", "body/method/[oneOf]/Transfer/iban")]
    [InlineData("body", "method.iban", "request", "body/method/[anyOf]/#0/iban")]
    [InlineData("response 201", "score", "201", "body/score")]
    // The new version moves it: the contract in force holds nothing there yet.
    [InlineData("body", "note", "request", "body/details/note")]
    [InlineData("body", "note", "request", "query/note")]
    [InlineData("response 201", "rating", "200", "body/details/rating")]
    // The change names it: a value, an alternative on its way.
    [InlineData("body", "note", "request", "body/amount", "InternalNote.note")]
    [InlineData("body", "note", "request", "body/method/[oneOf]/Note/iban")]
    public void A_change_of_what_is_masked_is_not_shown(string place, string path, string part, string location, string value = "")
    {
        var open = OpenPart.Of(Contract(), Masked(new MaskedField(Refunds, new FieldSpot(place, path))));

        Assert.Empty(open.Shown(In(Published(Change(part, location, value))), NoName));
    }

    [Theory]
    [InlineData("body", "note", "request", "body/amount")]
    [InlineData("body", "note", "request", "body")]
    [InlineData("body", "note", "", "")]
    // The place itself is no name: « body » masked tells nothing of a change of the body.
    [InlineData("query", "body", "request", "body/amount")]
    // The same name, held by the contract at another place that is not masked, stays.
    [InlineData("response 201", "amount", "request", "body/amount")]
    [InlineData("response 201", "score", "request", "query/score")]
    // Nor does the place it stands at hide another of the same name, new: the masked one did not move.
    [InlineData("response 201", "score", "200", "body/details/score")]
    public void A_change_of_the_rest_is_shown_dated_by_the_day_its_guide_was_published_in_UTC(string place, string path, string part, string location)
    {
        var open = OpenPart.Of(Contract(), Masked(new MaskedField(Refunds, new FieldSpot(place, path))));
        var change = Published(Change(part, location));

        var shown = Assert.Single(open.Shown(In(change), NoName));

        Assert.Equal((change.Change, new DateOnly(2026, 12, 16)), (shown.Change, shown.Guide.ReviewedOn));
        Assert.Equal(new PartnerGuideText("Voyez.", Code), shown.Guide.Text);
    }

    [Theory]
    // The masked field leaves its place, itself or with what holds it: the new one may be it.
    [InlineData("request", "body/details/note", "property", "removed", false)]
    [InlineData("request", "body/details", "property", "removed", false)]
    [InlineData("request", "body", "body", "removed", false)]
    // It stays: it was not what was removed, or it was only changed.
    [InlineData("request", "body/amount", "property", "removed", true)]
    [InlineData("201", "body/details/note", "property", "removed", true)]
    [InlineData("request", "body/details/note", "required", "removed", true)]
    [InlineData("request", "body/details/note", "property", "added", true)]
    public void A_new_field_of_the_name_of_a_masked_one_is_shown_unless_this_one_may_have_moved_there(string part, string location, string kind, string sign, bool shown)
    {
        var masked = new FieldSpot("body", "details.note");
        var open = OpenPart.Of(MaskableContract.Of([Operation(Refunds, "refunds.create", [masked, new FieldSpot("body", "amount")])]), Masked(new MaskedField(Refunds, masked)));
        var added = Published(Change("request", "body/note"));
        var other = new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart(part), [.. location.Split('/')]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(string.Empty))),
            new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict("breaking")));

        Assert.Equal(shown, open.Shown(In([added], added.Change.Change, other), NoName).Any());
    }

    [Fact]
    public void What_another_operation_removes_moves_nothing_here()
    {
        var masked = new FieldSpot("body", "details.note");
        var open = OpenPart.Of(MaskableContract.Of([Operation(Refunds, "refunds.create", [masked]), Operation(Payment, "payments.get", [masked])]), Masked(new MaskedField(Refunds, masked)));
        var added = Published(Change("request", "body/note"));

        Assert.Single(open.Shown(new PublishedVersion(new ComparedRelease(PaymentsProposal.Of(Proposing, "3.0.0", Reviewed,
        [
            new ChangedOperation(added.Change.Operation, new OperationChanges([added.Change.Change])),
            new ChangedOperation(new OperationName(Payment, null), new OperationChanges([PaymentsProposal.Change("request", "body.details.note", "property", string.Empty, "removed", "breaking")])),
        ]), null), [added]), NoName));
    }

    [Fact]
    public void A_field_masked_in_another_operation_hides_no_change_of_this_one_and_its_guide_may_name_it()
    {
        var open = OpenPart.Of(
            MaskableContract.Of([Operation(Refunds, "refunds.create", [new FieldSpot("body", "amount")]), Operation(Payment, "payments.get", [new FieldSpot("response 200", "reason")])]),
            Masked(new MaskedField(Payment, new FieldSpot("response 200", "reason"))));
        var code = new CallPair("Amount = 1", "Amount = 1, Reason = 2");

        var shown = Assert.Single(open.Shown(In(Published(Change("request", "body/reason", "reason"), "Envoyez reason.", code)), NoName));

        Assert.Equal(new PartnerGuideText("Envoyez reason.", code), shown.Guide.Text);
        Assert.Null(Assert.Single(open.Shown(In(Published(Change("request", "body/amount"), "Comme reason.", Code)), NoName)).Guide.Text.Explanation);
    }

    [Fact]
    public void What_a_partner_does_not_read_or_not_whole_is_told_apart_for_the_owner_team()
    {
        var open = OpenPart.Of(Contract(), Masked(new MaskedField(Refunds, new FieldSpot("response 201", "score"))));
        var hidden = Published(Change("201", "body/score"));
        var (unexplained, uncoded) = (Published(Change("request", "body/amount"), "Demandez à payments-team."), Published(Change("request", "body/a"), "Voyez.", new CallPair("Team = payments-team", null)));
        var whole = Published(Change("request", "body/b"));

        Assert.Equal([hidden, unexplained, uncoded], open.Withheld(In([hidden, unexplained, whole, uncoded]), InternalNames.Of(["payments-team"], [])));
        Assert.Equal([hidden, unexplained, whole, uncoded], open.Withheld(In([hidden, unexplained, whole, uncoded]), InternalNames.Unreadable));
    }

    [Fact]
    public void A_change_of_an_operation_masked_is_not_shown_even_when_the_contract_no_longer_holds_it()
    {
        var gone = new NamedChange(new OperationName(new OperationKey("DELETE /methods/{methodId}"), null), Change(string.Empty, string.Empty));
        var open = OpenPart.Of(Contract(), Masked(new MaskedOperation(new OperationKey("DELETE /methods/{id}"))));

        Assert.Empty(open.Shown(In(Published(gone)), NoName));
        Assert.Single(OpenPart.Of(Contract(), Masks.None).Shown(In(Published(gone)), NoName));
    }

    [Fact]
    public void The_code_never_names_a_field_masked_in_the_request_even_when_a_partner_reads_that_name_in_a_response()
    {
        var open = OpenPart.Of(Contract(), Masked(new MaskedField(Refunds, new FieldSpot("query", "score"))));

        var shown = Assert.Single(open.Shown(In(Published(Change("request", "body/amount"), "Le champ score est lu.", new CallPair("Score = 7", "Amount = 1"))), NoName));

        Assert.Equal(new PartnerGuideText("Le champ score est lu.", null), shown.Guide.Text);
    }

    [Theory]
    [InlineData("InternalScore = 7", false)]
    [InlineData("Score = 7", true)]
    public void A_field_whose_name_only_holds_a_masked_one_does_not_withhold_the_code(string before, bool withheld)
    {
        var contract = MaskableContract.Of([Operation(Refunds, "refunds.create", [new FieldSpot("body", "score"), new FieldSpot("body", "internalScore")])]);
        var open = OpenPart.Of(contract, Masked(new MaskedField(Refunds, new FieldSpot("body", "score"))));

        var shown = Assert.Single(open.Shown(In(Published(Change("request", "body/internalScore"), "Voyez.", new CallPair(before, null))), NoName));

        Assert.Equal(withheld, shown.Guide.Text.Code is null);
    }

    [Fact]
    public void The_name_of_a_masked_example_withholds_the_text_that_writes_it()
    {
        var open = OpenPart.Of(Contract(), Masked(new MaskedExample(Refunds, "remboursement-vip")));

        var shown = Assert.Single(open.Shown(In(Published(Change("request", "body/amount"), "Voir remboursement-vip.", Code)), NoName));

        Assert.Equal(new PartnerGuideText(null, Code), shown.Guide.Text);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    // Accepted before its origin was kept: whatever its example has become since.
    [InlineData(null, false)]
    public void The_code_of_a_guide_is_shown_when_its_example_is_known_not_to_come_from_the_traffic(bool? accepted, bool shown)
    {
        var change = Published(Change("request", "body/amount"), "Voyez.", Code, new GuideExample("nominal", accepted));

        var guide = Assert.Single(OpenPart.Of(Contract(), Masks.None).Shown(In(change), NoName)).Guide;

        Assert.Equal(shown ? Code : null, guide.Text.Code);
    }

    [Fact]
    public void A_guide_without_calls_shows_none()
    {
        var change = new PublishedChange(Named(Change("request", "body/amount")), Review(new PublishedGuide(new GuideExplanation("Voyez."), null)));

        var guide = Assert.Single(OpenPart.Of(Contract(), Masks.None).Shown(In(change), NoName)).Guide;

        Assert.Equal(new PartnerGuideText("Voyez.", null), guide.Text);
    }

    private static PullRequestKey Proposing => new(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42));

    /// <summary>These published changes, in the version that brings them.</summary>
    private static PublishedVersion In(params PublishedChange[] published) => In(published, [.. published.Select(change => change.Change.Change)]);

    private static PublishedVersion In(PublishedChange[] published, params OperationChange[] changes) => new(
        new ComparedRelease(PaymentsProposal.Of(Proposing, "3.0.0", Reviewed, [new ChangedOperation(published[0].Change.Operation, new OperationChanges(changes))]), null), published);

    private static MaskableContract Contract() => MaskableContract.Of(
    [
        Operation(Refunds, "refunds.create", [new FieldSpot("body", "amount"), new FieldSpot("query", "score"), new FieldSpot("header", "trace"), new FieldSpot("response 201", "amount"), new FieldSpot("response 201", "score")]),
        Operation(Payment, "payments.get", [new FieldSpot("path", "id")]),
    ]);

    private static MaskableOperation Operation(OperationKey key, string id, IReadOnlyList<FieldSpot> fields) => new(
        new NamedOperation(key, new OperationId(id)), new MaskableParts([.. fields.Select(field => new MaskableField(field, false))], []));

    private static Masks Masked(MaskedPart part) => Masks.Of([new PartnerMask(part, null)]);

    private static OperationChange Change(string part, string location, string value = "") => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location.Split('/', StringSplitOptions.RemoveEmptyEntries)]), new ChangeFacet(new ChangeKind("required"), new ChangeValue(value))),
        new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")));

    private static NamedChange Named(OperationChange change) => new(new OperationName(Refunds, new OperationId("refunds.create")), change);

    private static PublishedChange Published(OperationChange change, string explanation = "Voyez.", CallPair? code = null, GuideExample? example = null) => new(
        Named(change), Review(new PublishedGuide(new GuideExplanation(explanation), new MigrationCalls(example ?? new GuideExample("nominal", false), code ?? Code))));

    private static PublishedChange Published(NamedChange change) => new(change, Review(new PublishedGuide(new GuideExplanation("Voyez."), null)));

    private static MigrationGuideReview Review(PublishedGuide guide) =>
        new(new MigrationGuideId("3f9c2a71b04e8d15"), new GuideVerdict(new GuideReviewer(new TeamSpaceId("payments-team"), Reviewed), guide));
}
