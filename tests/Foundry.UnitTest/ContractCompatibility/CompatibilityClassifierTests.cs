using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>
/// The table of <c>diff.classifier v1</c> (E1.14, PRD §8) and how a change holds the facts under it. Each row is a fact
/// removed or added in a request or a response of <c>POST /orders</c>. Ports <c>CompatibilityClassifierTest</c>.
/// </summary>
public sealed class CompatibilityClassifierTests
{
    private static readonly FactPlace Create = FactPlace.Of(new OperationKey("POST /orders"));
    private static readonly FactPlace RequestField = Create.Request().Then("body").Then("customer");
    private static readonly FactPlace ResponseField = Create.Response("201").Then("body").Then("status");

    private static readonly FacetKind[] Kinds =
    [
        FacetKind.Operation, FacetKind.Response, FacetKind.Parameter, FacetKind.Body, FacetKind.Property, FacetKind.Required,
        FacetKind.Type, FacetKind.Typed, FacetKind.Nullable, FacetKind.Enumeration, FacetKind.EnumValue,
        FacetKind.Alternative, FacetKind.Unresolved, FacetKind.Named,
    ];

    [Theory]
    [InlineData("operation", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("operation", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("response", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("response", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    [InlineData("parameter", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("parameter", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("property", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("property", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("required", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Compatible)]
    [InlineData("required", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Breaking)]
    [InlineData("required", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("required", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("type", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("type", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("typed", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Compatible)]
    [InlineData("typed", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Breaking)]
    [InlineData("typed", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("typed", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    [InlineData("body", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("body", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("body", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("body", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("unresolved", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Risky)]
    [InlineData("unresolved", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Breaking)]
    [InlineData("unresolved", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Risky)]
    [InlineData("unresolved", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Breaking)]
    [InlineData("type", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("type", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    [InlineData("nullable", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("nullable", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("nullable", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Compatible)]
    [InlineData("nullable", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    [InlineData("enumeration", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Compatible)]
    [InlineData("enumeration", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Breaking)]
    [InlineData("enumeration", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Risky)]
    [InlineData("enumeration", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("enum-value", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("enum-value", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("enum-value", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("enum-value", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    [InlineData("alternative", MessageFlow.Request, ChangeSign.Removed, ChangeVerdict.Breaking)]
    [InlineData("alternative", MessageFlow.Request, ChangeSign.Added, ChangeVerdict.Compatible)]
    [InlineData("alternative", MessageFlow.Response, ChangeSign.Removed, ChangeVerdict.Compatible)]
    [InlineData("alternative", MessageFlow.Response, ChangeSign.Added, ChangeVerdict.Risky)]
    public void Each_fact_is_classified_by_its_kind_its_flow_and_its_sign(string kind, MessageFlow flow, ChangeSign sign, ChangeVerdict verdict)
    {
        var fact = new ShapeFact(Place(flow), new Facet(Kinds.Single(known => known.Identifier == kind), "PAID"));
        var with = new ShapeFacts([fact]);
        var without = new ShapeFacts([]);

        var report = sign == ChangeSign.Removed
            ? CompatibilityClassifier.Classify(Shape("1.3.0", with), Shape("1.3.0", without))
            : CompatibilityClassifier.Classify(Shape("1.3.0", without), Shape("1.3.0", with));

        Assert.Equal([new ClassifiedChange(new ContractChange(fact, sign), verdict)], report.Changes.Values);
        Assert.Equal(Compatibility.Of(verdict), report.Compatibility);
    }

    [Fact]
    public void A_removed_property_holds_the_facts_under_it_and_at_its_place()
    {
        var email = RequestField.Then("email");
        var property = new ShapeFact(email, Facet.Of(FacetKind.Property));
        var current = new ShapeFacts([property, Fact(email, FacetKind.Required), new ShapeFact(email.Then("[]"), new Facet(FacetKind.Type, "string"))]);

        var report = CompatibilityClassifier.Classify(Shape("1.3.0", current), Shape("1.3.0", new ShapeFacts([])));

        Assert.Equal([new ClassifiedChange(new ContractChange(property, ChangeSign.Removed), ChangeVerdict.Breaking)], report.Changes.Values);
    }

    [Fact]
    public void An_enumeration_added_to_a_request_holds_its_values_but_not_its_type()
    {
        var enumeration = Fact(RequestField, FacetKind.Enumeration);
        var value = new ShapeFact(RequestField, new Facet(FacetKind.EnumValue, "GOLD"));
        var type = new ShapeFact(RequestField, new Facet(FacetKind.Type, "string"));
        var typed = Fact(RequestField, FacetKind.Typed);

        var report = CompatibilityClassifier.Classify(Shape("1.3.0", new ShapeFacts([])), Shape("1.3.0", new ShapeFacts([enumeration, value, type, typed])));

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(enumeration, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(type, ChangeSign.Added), ChangeVerdict.Breaking),
            ],
            report.Changes.Values);
    }

    [Fact]
    public void The_type_of_a_new_request_property_does_not_make_it_breaking()
    {
        var property = Fact(RequestField, FacetKind.Property);
        var type = new ShapeFact(RequestField, new Facet(FacetKind.Type, "object"));
        var typed = Fact(RequestField, FacetKind.Typed);

        var report = CompatibilityClassifier.Classify(Shape("1.3.0", new ShapeFacts([])), Shape("1.3.0", new ShapeFacts([property, type, typed])));

        Assert.Equal([new ClassifiedChange(new ContractChange(property, ChangeSign.Added), ChangeVerdict.Compatible)], report.Changes.Values);
    }

    [Fact]
    public void A_type_more_widens_a_request_and_no_type_at_all_relaxes_it()
    {
        var typed = Fact(RequestField, FacetKind.Typed);
        var text = new ShapeFact(RequestField, new Facet(FacetKind.Type, "string"));
        var number = new ShapeFact(RequestField, new Facet(FacetKind.Type, "integer"));

        var widened = CompatibilityClassifier.Classify(Contract(typed, text), Contract(typed, text, number));
        var relaxed = CompatibilityClassifier.Classify(Contract(typed, text), Contract());

        Assert.Equal([new ClassifiedChange(new ContractChange(number, ChangeSign.Added), ChangeVerdict.Compatible)], widened.Changes.Values);
        Assert.Equal([new ClassifiedChange(new ContractChange(text, ChangeSign.Removed), ChangeVerdict.Compatible)], relaxed.Changes.Values);
    }

    [Fact]
    public void A_reference_resolved_holds_the_shape_it_gives_and_is_risky()
    {
        var unresolved = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/Adress"));
        var typed = Fact(RequestField, FacetKind.Typed);
        var street = Fact(RequestField.Then("street"), FacetKind.Property);
        var required = Fact(ResponseField.Then("street"), FacetKind.Required);

        var report = CompatibilityClassifier.Classify(Contract(unresolved), Contract(typed, street, required));

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(unresolved, ChangeSign.Removed), ChangeVerdict.Risky),
                new ClassifiedChange(new ContractChange(required, ChangeSign.Added), ChangeVerdict.Compatible),
            ],
            report.Changes.Values);
    }

    [Fact]
    public void A_reference_resolved_to_a_shape_that_requires_a_request_field_breaks()
    {
        var unresolved = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/Adress"));
        var street = Fact(RequestField.Then("street"), FacetKind.Property);
        var required = Fact(RequestField.Then("street"), FacetKind.Required);
        var elsewhere = Fact(Create.Request().Then("body").Then("note"), FacetKind.Required);

        var report = CompatibilityClassifier.Classify(Contract(unresolved), Contract(street, required));
        var unrelated = CompatibilityClassifier.Classify(Contract(unresolved), Contract(elsewhere));

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(required, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(unresolved, ChangeSign.Removed), ChangeVerdict.Risky),
            ],
            report.Changes.Values);
        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(elsewhere, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(unresolved, ChangeSign.Removed), ChangeVerdict.Risky),
            ],
            unrelated.Changes.Values);
    }

    // A property and the reference at its place never hold each other: the property removed or added is listed, with
    // its unresolved reference
    [Fact]
    public void A_property_with_an_unresolved_reference_is_listed_removed_or_added()
    {
        var customer = ResponseField.Parent().Then("customer");
        var property = Fact(customer, FacetKind.Property);
        var unresolved = new ShapeFact(customer, new Facet(FacetKind.Unresolved, "#/components/schemas/Custmer"));
        var phone = Fact(RequestField.Then("phone"), FacetKind.Property);
        var required = Fact(RequestField.Then("phone"), FacetKind.Required);
        var dangling = new ShapeFact(RequestField.Then("phone"), new Facet(FacetKind.Unresolved, "#/components/schemas/Phnoe"));

        var removed = CompatibilityClassifier.Classify(Contract(property, unresolved), Contract());
        var added = CompatibilityClassifier.Classify(Contract(), Contract(phone, required, dangling));

        Assert.Equal([new ClassifiedChange(new ContractChange(property, ChangeSign.Removed), ChangeVerdict.Breaking)], removed.Changes.Values);
        Assert.Equal([new ClassifiedChange(new ContractChange(phone, ChangeSign.Added), ChangeVerdict.Breaking)], added.Changes.Values);
    }

    [Fact]
    public void Two_unresolved_references_at_one_place_are_both_listed()
    {
        var before = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/A"));
        var after = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/B"));

        Assert.Equal(2, CompatibilityClassifier.Classify(Contract(before), Contract(after)).Changes.Values.Count);
    }

    // $ref Order compared with oneOf [Order, Customer] is the alternative Order: wrapping it adds Customer and removes
    // nothing; the name is never compared
    [Fact]
    public void A_schema_referenced_alone_is_the_alternative_of_its_name()
    {
        var body = Create.Response("201").Then("body");
        var owner = Fact(body, FacetKind.Body);
        ShapeFact[] plain =
        [
            owner, new ShapeFact(body, new Facet(FacetKind.Named, "Order")), Fact(body, FacetKind.Typed), Fact(body.Then("id"), FacetKind.Property),
        ];
        var order = body.Alternative("oneOf", "Order");
        var other = body.Alternative("oneOf", "Customer");
        var customer = new ShapeFact(other, new Facet(FacetKind.Alternative, "Customer"));
        ShapeFact[] wrapped =
        [
            owner, new ShapeFact(order, new Facet(FacetKind.Alternative, "Order")), new ShapeFact(order, new Facet(FacetKind.Named, "Order")),
            Fact(order, FacetKind.Typed), Fact(order.Then("id"), FacetKind.Property), customer,
            new ShapeFact(other, new Facet(FacetKind.Named, "Customer")), Fact(other.Then("email"), FacetKind.Property),
        ];

        var report = CompatibilityClassifier.Classify(Contract(plain), Contract(wrapped));
        var renamed = CompatibilityClassifier.Classify(
            Contract(plain),
            Contract([.. plain.Select(fact => fact.Facet.Kind == FacetKind.Named ? new ShapeFact(body, new Facet(FacetKind.Named, "Purchase")) : fact)]));

        Assert.Equal([new ClassifiedChange(new ContractChange(customer, ChangeSign.Added), ChangeVerdict.Risky)], report.Changes.Values);
        Assert.Equal(Compatibility.Unchanged, renamed.Compatibility);
        Assert.Equal(
            [new ClassifiedChange(new ContractChange(customer, ChangeSign.Removed), ChangeVerdict.Compatible)],
            CompatibilityClassifier.Classify(Contract(wrapped), Contract(plain)).Changes.Values);
    }

    // Two changes that would hold each other at one place end, never loop
    [Fact]
    public void Two_holders_at_one_place_are_classified_without_looping()
    {
        var place = RequestField.Then("payment");

        var report = CompatibilityClassifier.Classify(
            Contract(), Contract(Fact(place, FacetKind.Property), new ShapeFact(place, new Facet(FacetKind.Alternative, "Paypal"))));

        Assert.Equal(FacetKind.Property, Assert.Single(report.Changes.Values).Change.Fact.Facet.Kind);
        Assert.Equal(Compatibility.Compatible, report.Compatibility);
    }

    // A field required inside an optional object breaks no client that leaves the object out: under a reference
    // resolved, only street is listed
    [Fact]
    public void A_field_required_in_an_optional_object_of_a_resolved_shape_is_not_listed()
    {
        var unresolved = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/Adress"));
        var street = RequestField.Then("street");
        var geo = RequestField.Then("geo");
        var streetRequired = Fact(street, FacetKind.Required);
        var resolved = Contract(
            Fact(street, FacetKind.Property), streetRequired, Fact(geo, FacetKind.Property), Fact(geo.Then("lat"), FacetKind.Property),
            Fact(geo.Then("lat"), FacetKind.Required));

        var report = CompatibilityClassifier.Classify(Contract(unresolved), resolved);

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(streetRequired, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(unresolved, ChangeSign.Removed), ChangeVerdict.Risky),
            ],
            report.Changes.Values);
    }

    // Under a reference resolved, a field required through required properties and array items is listed; one required
    // in an alternative is not
    [Fact]
    public void A_field_required_all_the_way_down_is_listed_but_not_one_of_an_alternative()
    {
        var unresolved = new ShapeFact(RequestField, new Facet(FacetKind.Unresolved, "#/components/schemas/Lne"));
        var tags = RequestField.Then("tags");
        var name = tags.Then("[]").Then("name");
        var card = RequestField.Alternative("oneOf", "Card");
        var tagsRequired = Fact(tags, FacetKind.Required);
        var nameRequired = Fact(name, FacetKind.Required);
        var resolved = Contract(
            Fact(tags, FacetKind.Property), tagsRequired, Fact(name, FacetKind.Property), nameRequired,
            new ShapeFact(card, new Facet(FacetKind.Alternative, "Card")), Fact(card.Then("number"), FacetKind.Property),
            Fact(card.Then("number"), FacetKind.Required));

        var report = CompatibilityClassifier.Classify(Contract(unresolved), resolved);

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(tagsRequired, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(nameRequired, ChangeSign.Added), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(unresolved, ChangeSign.Removed), ChangeVerdict.Risky),
            ],
            report.Changes.Values);
    }

    [Fact]
    public void An_alternative_holds_the_facts_of_its_own_place()
    {
        var paypal = RequestField.Alternative("oneOf", "Paypal");
        var alternative = new ShapeFact(paypal, new Facet(FacetKind.Alternative, "Paypal"));

        var report = CompatibilityClassifier.Classify(
            Contract(), Contract(alternative, Fact(paypal.Then("email"), FacetKind.Property), Fact(paypal.Then("email"), FacetKind.Required)));

        Assert.Equal([new ClassifiedChange(new ContractChange(alternative, ChangeSign.Added), ChangeVerdict.Compatible)], report.Changes.Values);
    }

    [Fact]
    public void A_change_under_a_place_that_stays_is_listed()
    {
        var property = Fact(RequestField, FacetKind.Property);
        var type = new ShapeFact(RequestField, new Facet(FacetKind.Type, "object"));

        var report = CompatibilityClassifier.Classify(Contract(property, type), Contract(property));

        Assert.Equal([new ClassifiedChange(new ContractChange(type, ChangeSign.Removed), ChangeVerdict.Breaking)], report.Changes.Values);
    }

    [Fact]
    public void An_added_response_holds_nothing_of_another_sign_nor_another_place()
    {
        var gone = new ShapeFact(ResponseField, new Facet(FacetKind.EnumValue, "PAID"));
        var response = Fact(Create.Response("400"), FacetKind.Response);
        var elsewhere = Fact(Create.Response("4001"), FacetKind.Response);

        var report = CompatibilityClassifier.Classify(Shape("1.3", new ShapeFacts([gone])), Shape("1.3", new ShapeFacts([response, elsewhere])));

        Assert.Equal(
            [
                new ClassifiedChange(new ContractChange(gone, ChangeSign.Removed), ChangeVerdict.Breaking),
                new ClassifiedChange(new ContractChange(response, ChangeSign.Added), ChangeVerdict.Risky),
                new ClassifiedChange(new ContractChange(elsewhere, ChangeSign.Added), ChangeVerdict.Risky),
            ],
            report.Changes.Values);
        Assert.Equal(new ContractVersion("2.0"), report.Suggested);
    }

    [Fact]
    public void The_same_shape_is_unchanged_and_calls_for_a_patch()
    {
        var facts = new ShapeFacts([Fact(Create, FacetKind.Operation)]);

        var report = CompatibilityClassifier.Classify(Shape("1.3.0", facts), Shape("2.0.0", facts));

        Assert.Equal(Compatibility.Unchanged, report.Compatibility);
        Assert.Equal(new ContractVersion("1.3.1"), report.Suggested);
        Assert.Equal("diff.classifier v1", CompatibilityClassifier.Algorithm.Text());
    }

    [Fact]
    public void A_place_knows_its_operation_its_part_and_its_location()
    {
        Assert.Equal("POST /orders", ResponseField.Operation);
        Assert.Equal("201", ResponseField.Part);
        Assert.Equal(["body", "status"], ResponseField.Location);
        Assert.Equal(MessageFlow.Response, ResponseField.Flow);
        Assert.Equal(string.Empty, Create.Part);
        Assert.Empty(Create.Location);
        Assert.Equal(MessageFlow.Request, Create.Flow);
        Assert.False(ResponseField.Encloses(Create));
        Assert.Throws<ArgumentNullException>(() => new Facet(FacetKind.Type, null!));
    }

    private static FactPlace Place(MessageFlow flow) => flow == MessageFlow.Request ? RequestField : ResponseField;

    private static ShapeFact Fact(FactPlace place, FacetKind kind) => new(place, Facet.Of(kind));

    private static ContractShape Shape(string version, ShapeFacts facts) => new(new ContractVersion(version), facts);

    /// <summary>A contract 1.3.0 of these facts.</summary>
    private static ContractShape Contract(params ShapeFact[] facts) => Shape("1.3.0", new ShapeFacts(facts));
}
