using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMasks;

/// <summary>
/// The rules of the masks beyond the scenarios (FR-602, Q1, Q2, Q3): what a mask covers, how it follows its operation from one
/// version to the next, what the journal keeps, what the contract admits, and the names a text may not write.
/// </summary>
public sealed class PartnerMaskRulesTest
{
    private static readonly ApiName Payments = new("acme-payments");
    private static readonly ApiName Ledger = new("acme-ledger");
    private static readonly NamedOperation Refund = new(new OperationKey("POST /refunds/{id}"), new OperationId("refunds.create"));
    private static readonly PartnerDecisionTrace Trace = new(new PartnerDecider("Inès"), new DateTimeOffset(2026, 12, 14, 10, 5, 0, TimeSpan.Zero));

    [Theory]
    [InlineData("body", "customer", "body", "customer", true)]
    [InlineData("body", "customer", "body", "customer.email", true)]
    [InlineData("body", "customer", "body", "customer[].email", true)]
    [InlineData("body", "customer[]", "body", "customer[].email", true)]
    [InlineData("body", "customer", "body", "customerId", false)]
    [InlineData("body", "customer.email", "body", "customer", false)]
    [InlineData("body", "id", "response 200", "id", false)]
    [InlineData("response 200", "id", "response 201", "id", false)]
    public void A_masked_field_covers_itself_and_what_it_holds_at_its_place_alone(string place, string path, string otherPlace, string otherPath, bool hidden)
    {
        var masks = Masks(new MaskedField(Refund.Key, new FieldSpot(place, path)));

        Assert.Equal(hidden, masks.Hide(Refund, new FieldSpot(otherPlace, otherPath)));
        Assert.False(masks.Hide(Refund));
        Assert.False(masks.Hide(Refund, "nominal"));
    }

    [Fact]
    public void A_masked_example_covers_the_example_of_that_name_of_its_operation_alone()
    {
        var masks = Masks(new MaskedExample(Refund.Key, "nominal"));

        Assert.True(masks.Hide(Refund, "nominal"));
        Assert.False(masks.Hide(Refund, "Nominal"));
        Assert.False(masks.Hide(new NamedOperation(new OperationKey("GET /refunds"), null), "nominal"));
        Assert.False(masks.Hide(Refund));
        Assert.False(masks.Hide(Refund, new FieldSpot("body", "nominal")));
    }

    [Theory]
    [InlineData("POST /refunds/{refundId}", null, true)]
    [InlineData("PUT /payments/{id}/refund", "refunds.create", true)]
    [InlineData("POST /refunds", "refunds.make", false)]
    [InlineData("GET /refunds/{id}", null, false)]
    public void A_mask_follows_its_operation_by_its_verb_and_path_or_by_its_operationId(string key, string? id, bool hidden) =>
        Assert.Equal(hidden, Masks(new MaskedOperation(Refund.Key)).Hide(new NamedOperation(new OperationKey(key), id is null ? null : new OperationId(id))));

    [Fact]
    public void A_mask_of_an_operation_without_operationId_follows_no_other_that_has_none()
    {
        var masks = Domain.Catalogue.PartnerMasks.Of([new PartnerMask(new MaskedOperation(new OperationKey("GET /a")), null)]);

        Assert.True(masks.Hide(new NamedOperation(new OperationKey("GET /a"), null)));
        Assert.False(masks.Hide(new NamedOperation(new OperationKey("GET /b"), null)));
        Assert.Equal("GET /a", masks.Single().OperationName);
    }

    [Fact]
    public void Nothing_is_masked_before_the_first_decision_and_the_last_one_about_a_part_decides()
    {
        var operation = new MaskedOperation(Refund.Key);
        var field = new MaskedField(Refund.Key, new FieldSpot("body", "note"));
        var decisions = PartnerMaskDecisions.Of([
            Decision(Payments, operation, PartnerMaskKind.Masking), Decision(Payments, field, PartnerMaskKind.Masking), Decision(Ledger, operation, PartnerMaskKind.Masking),
            Decision(Payments, operation, PartnerMaskKind.Lifting), Decision(Payments, operation, PartnerMaskKind.Masking),
        ]);

        Assert.Empty(PartnerMaskDecisions.None.InForce(Payments));
        Assert.Equal([field, operation], decisions.InForce(Payments).Select(mask => mask.Part));
        Assert.Equal([operation], decisions.InForce(Ledger).Select(mask => mask.Part));
        Assert.Equal([operation, operation, field, operation], decisions.About(Payments).Select(decision => decision.Mask.Part));
        Assert.Equal([true, false, true, true], decisions.About(Payments).Select(decision => decision.Masks));
        Assert.Equal([Ledger], decisions.About(new HashSet<ApiName> { Ledger }).Select(decision => decision.Api));
    }

    [Fact]
    public void An_entry_that_changes_nothing_is_not_a_decision_the_first_of_two_alike_stays()
    {
        var operation = new MaskedOperation(Refund.Key);
        var second = Decision(Payments, operation, PartnerMaskKind.Masking) with { Trace = Trace with { By = new PartnerDecider("Lucas") } };

        var decisions = PartnerMaskDecisions.Of([
            Decision(Payments, operation, PartnerMaskKind.Lifting), Decision(Payments, operation, PartnerMaskKind.Masking), second,
        ]);

        Assert.Equal("Inès", Assert.Single(decisions).Trace.By.Name);
        Assert.Single(decisions.InForce(Payments));
    }

    [Fact]
    public void A_move_that_changes_nothing_traces_nothing_and_lifting_names_the_operation_as_the_mask_did()
    {
        var operation = new MaskedOperation(Refund.Key);
        var masked = PartnerMaskDecisions.Of([Decision(Payments, operation, PartnerMaskKind.Masking)]);
        var unnamed = new ApiMask(Payments, new PartnerMask(operation, null));

        Assert.Null(masked.Decide(new PartnerMaskMove(unnamed, PartnerMaskKind.Masking), Trace));
        Assert.Null(PartnerMaskDecisions.None.Decide(new PartnerMaskMove(unnamed, PartnerMaskKind.Lifting), Trace));
        Assert.Null(masked.Decide(new PartnerMaskMove(unnamed with { Api = Ledger }, PartnerMaskKind.Lifting), Trace));
        Assert.Equal(Decision(Payments, operation, PartnerMaskKind.Lifting), masked.Decide(new PartnerMaskMove(unnamed, PartnerMaskKind.Lifting), Trace));
        Assert.Equal(Decision(Payments, operation, PartnerMaskKind.Masking), PartnerMaskDecisions.None.Decide(Decision(Payments, operation, PartnerMaskKind.Masking).Move, Trace));
    }

    [Fact]
    public void The_contract_admits_what_it_holds_and_a_partner_can_do_without()
    {
        var contract = MaskableContract.Of([
            Operation("GET /a", "a.list", [new("body", "other")]),
            Operation(Refund.Key.Value, "refunds.create", [new("body", "customer"), new("body", "customer.email", true), new("response 200", "id", true)], "nominal"),
        ]);

        Assert.All(
            (MaskedPart[])[new MaskedOperation(Refund.Key), Field("body", "customer"), Field("response 200", "id"), new MaskedExample(Refund.Key, "nominal")],
            part => Assert.Equal(new PartnerMask(part, new OperationId("refunds.create")), contract.Admit(part)));
        Assert.All(
            (MaskedPart[])[new MaskedOperation(new OperationKey("GET /refunds")), Field("body", "other"), Field("response 201", "id"), Field("body", "cust"), new MaskedExample(Refund.Key, "other")],
            part => Assert.Equal(part.Operation.Value, Assert.Throws<PartnerMaskTargetUnknownException>(() => contract.Admit(part)).Operation));
        var refused = Assert.Throws<PartnerMaskRequiredFieldException>(() => contract.Admit(Field("body", "customer.email")));
        Assert.Equal(("customer.email", "refunds.create"), (refused.Field, refused.Operation));
    }

    [Fact]
    public void A_mask_stands_on_the_next_version_hides_nothing_when_its_part_is_gone_and_tells_a_field_become_required()
    {
        var next = MaskableContract.Of([
            Operation("PUT /payments/{id}/refund", "refunds.create", [new("body", "note", true), new("body", "reason"), new("response 200", "id", true)], "nominal"),
        ]);

        Assert.Equal(PartnerMaskStanding.Hiding, next.StandingOf(Mask(new MaskedOperation(Refund.Key))));
        Assert.Equal(PartnerMaskStanding.Hiding, next.StandingOf(Mask(Field("body", "reason"))));
        Assert.Equal(PartnerMaskStanding.Hiding, next.StandingOf(Mask(Field("response 200", "id"))));
        Assert.Equal(PartnerMaskStanding.Hiding, next.StandingOf(Mask(new MaskedExample(Refund.Key, "nominal"))));
        Assert.Equal(PartnerMaskStanding.Required, next.StandingOf(Mask(Field("body", "note"))));
        Assert.Equal(PartnerMaskStanding.Absent, next.StandingOf(Mask(Field("body", "gone"))));
        Assert.Equal(PartnerMaskStanding.Absent, next.StandingOf(Mask(new MaskedExample(Refund.Key, "gone"))));
        Assert.Equal(PartnerMaskStanding.Absent, MaskableContract.Of([]).StandingOf(Mask(new MaskedOperation(Refund.Key))));
    }

    [Theory]
    [InlineData("Voir refunds.create.", true)]
    [InlineData("Voir REFUNDS.CREATE", true)]
    [InlineData("Appelez POST /refunds/{id} d'abord", true)]
    [InlineData("L'adresse /refunds/{id}", true)]
    [InlineData("L'adresse /api/refunds/{id}", false)]
    [InlineData("refunds.create.v2 et my.refunds.create", false)]
    [InlineData("refunds.createAll", false)]
    [InlineData("Le champ secretNote", true)]
    [InlineData("Le champ `customer.secretNote`,", true)]
    [InlineData("Le champ secretnote", true)]
    [InlineData("secretNotes, oldsecretNote, secretNoté, 1secretNote", false)]
    [InlineData("Le champ lié", false)]
    [InlineData("", false)]
    public void A_text_that_writes_a_hidden_name_whole_tells_it_whatever_its_case(string text, bool told)
    {
        var contract = MaskableContract.Of([
            Operation(Refund.Key.Value, "refunds.create", []), Operation("GET /customers", "customers.list", [new("body", "customer"), new("body", "customer.secretNote")]),
        ]);
        var masks = Domain.Catalogue.PartnerMasks.Of([
            Mask(new MaskedOperation(Refund.Key)),
            new PartnerMask(new MaskedField(new OperationKey("GET /customers"), new FieldSpot("body", "customer")), new OperationId("customers.list")),
        ]);

        Assert.Equal(told, MaskedNames.In(contract, masks).ToldBy(text));
    }

    [Fact]
    public void The_name_of_what_a_partner_still_reads_tells_nothing()
    {
        MaskableOperation[] operations =
        [
            Operation("GET /refunds", "refunds", [new("query", "id"), new("body", "id")]), Operation("POST /refunds", "refunds.create", [new("body", "note")]),
            Operation("GET /customers", "customers.list", [new("query", "page")]),
        ];
        var masks = Domain.Catalogue.PartnerMasks.Of([
            new PartnerMask(new MaskedOperation(new OperationKey("POST /refunds")), new OperationId("refunds.create")),
            new PartnerMask(new MaskedField(new OperationKey("GET /refunds"), new FieldSpot("body", "id")), new OperationId("refunds")),
        ]);

        var names = MaskedNames.In(MaskableContract.Of(operations), masks);

        // The path is still that of an operation shown; the field « id » is still in the query of its operation, not in the other.
        Assert.False(names.ToldBy("Voir /refunds"));
        Assert.True(names.ToldBy("Voir refunds.create"));
        Assert.True(names.ToldBy("Donnez un id"));
        Assert.False(names.ButThoseLeftIn([operations[0]], masks).ToldBy("Donnez un id"));
        Assert.True(names.ButThoseLeftIn([operations[2]], masks).ToldBy("Donnez un id"));
        Assert.True(names.ButThoseLeftIn([operations[0]], masks).ToldBy("Voir refunds.create"));
    }

    [Fact]
    public void A_field_only_a_masked_operation_holds_is_a_hidden_name_and_one_another_operation_shows_is_not()
    {
        var contract = MaskableContract.Of([
            Operation(Refund.Key.Value, "refunds.create", [new("body", "purgeReason"), new("body", "currency")]),
            Operation("GET /customers", "customers.list", [new("query", "Currency")]),
        ]);

        var names = MaskedNames.In(contract, Masks(new MaskedOperation(Refund.Key)));

        Assert.True(names.ToldBy("Donnez purgeReason"));
        Assert.False(names.ToldBy("Donnez currency"));
    }

    [Fact]
    public void The_names_of_what_the_contract_no_longer_holds_stay_untold()
    {
        var names = MaskedNames.In(MaskableContract.Of([]), Domain.Catalogue.PartnerMasks.Of([Mask(new MaskedOperation(Refund.Key)), Mask(Field("body", "customer.secretNote"))]));

        Assert.True(names.ToldBy("refunds.create est retirée"));
        Assert.True(names.ToldBy("secretNote est retiré"));
        Assert.False(names.ToldBy("customer"));
    }

    private static MaskedField Field(string place, string path) => new(Refund.Key, new FieldSpot(place, path));

    private static PartnerMask Mask(MaskedPart part) => new(part, Refund.Id);

    private static Domain.Catalogue.PartnerMasks Masks(MaskedPart part) => Domain.Catalogue.PartnerMasks.Of([Mask(part)]);

    private static PartnerMaskDecision Decision(ApiName api, MaskedPart part, PartnerMaskKind kind) => new(new PartnerMaskMove(new ApiMask(api, Mask(part)), kind), Trace);

    private static MaskableOperation Operation(string key, string id, IReadOnlyList<Spot> fields, params string[] examples) =>
        new(new NamedOperation(new OperationKey(key), new OperationId(id)),
            new MaskableParts([.. fields.Select(field => new MaskableField(new FieldSpot(field.Place, field.Path), field.Required))], [.. examples]));

    private sealed record Spot(string Place, string Path, bool Required = false);
}
