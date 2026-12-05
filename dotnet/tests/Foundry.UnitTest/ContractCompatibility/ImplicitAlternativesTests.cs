using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>A schema referenced alone, compared with the alternatives the other shape offers at its place, is the alternative of its name (E1.14).</summary>
public sealed class ImplicitAlternativesTests
{
    private static readonly FactPlace Body = FactPlace.Of(new OperationKey("POST /orders")).Request().Then("body");
    private static readonly FactPlace Order = Body.Alternative("oneOf", "Order");
    private static readonly ShapeFact Owner = Fact(Body, FacetKind.Body);
    private static readonly ShapeFact Required = Fact(Body, FacetKind.Required);
    private static readonly ShapeFact Offered = new(Order, new Facet(FacetKind.Alternative, "Order"));

    [Fact]
    public void A_schema_moves_to_the_alternative_of_its_name_and_its_owner_stays()
    {
        var plain = Facts(Owner, Required, Named(Body, "Order"), Fact(Body, FacetKind.Typed), Fact(Body, FacetKind.Nullable), Fact(Body.Then("id"), FacetKind.Property));
        var wrapper = Facts(Owner, Fact(Body, FacetKind.Typed), Offered, Fact(Body.Then("id"), FacetKind.Property));

        Assert.Equal(
            new HashSet<ShapeFact>
            {
                Owner, Required, Named(Order, "Order"), Fact(Order, FacetKind.Typed), Fact(Body, FacetKind.Typed),
                Fact(Order, FacetKind.Nullable), Fact(Order.Then("id"), FacetKind.Property), Offered,
            },
            new ImplicitAlternatives(wrapper).Aligned(plain).Values.ToHashSet());
    }

    [Fact]
    public void Only_the_outer_schema_moves()
    {
        var items = Body.Then("items");
        var line = items.Alternative("anyOf", "Line");
        var plain = Facts(Named(Body, "Order"), Named(items, "Line"), Fact(items, FacetKind.Property));
        var other = Facts(Offered, new ShapeFact(line, new Facet(FacetKind.Alternative, "Line")));

        Assert.Equal(
            new HashSet<ShapeFact>
            {
                Named(Order, "Order"), Named(Order.Then("items"), "Line"), Fact(Order.Then("items"), FacetKind.Property), Offered,
            },
            new ImplicitAlternatives(other).Aligned(plain).Values.ToHashSet());
    }

    [Fact]
    public void A_schema_stays_when_it_has_alternatives_itself_or_none_is_offered_under_its_name()
    {
        var offering = Facts(Named(Body, "Order"), Offered);
        var other = Facts(Offered, new ShapeFact(Body.Alternative("oneOf", "Customer"), new Facet(FacetKind.Alternative, "Customer")));
        var customer = Facts(Named(Body, "Customer"), Fact(Body, FacetKind.Typed));
        var namedOnly = Facts(Named(Body.Alternative("oneOf", "Purchase"), "Purchase"));
        var purchase = Facts(Named(Body, "Purchase"));

        Assert.Equal(offering, new ImplicitAlternatives(other).Aligned(offering));
        Assert.Equal(customer, new ImplicitAlternatives(Facts(Offered)).Aligned(customer));
        Assert.Equal(purchase, new ImplicitAlternatives(namedOnly).Aligned(purchase));
    }

    private static ShapeFacts Facts(params ShapeFact[] facts) => new(facts);

    private static ShapeFact Named(FactPlace place, string name) => new(place, new Facet(FacetKind.Named, name));

    private static ShapeFact Fact(FactPlace place, FacetKind kind) => new(place, Facet.Of(kind));
}
