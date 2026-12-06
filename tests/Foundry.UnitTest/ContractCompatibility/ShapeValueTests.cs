using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>The places, the facts and the changes of a shape compare by what they hold (E1.14), as Java's records do.</summary>
public sealed class ShapeValueTests
{
    private static readonly FactPlace Create = FactPlace.Of(new OperationKey("POST /orders"));

    [Fact]
    public void AResponseIsAResponseFromItsStatusOnAndAnEnclosingPlaceStartsTheOnesUnderIt()
    {
        Assert.Equal([MessageFlow.Request, MessageFlow.Request, MessageFlow.Response], [Create.Flow, Create.Request().Flow, Create.Response("201").Flow]);
        Assert.True(Create.Request().Encloses(Create.Request().Then("body")));
        Assert.True(Create.Request().Encloses(Create.Request()));
        Assert.False(Create.Request().Then("body").Encloses(Create.Request()));
        Assert.False(Create.Request().Encloses(Create.Response("201")));
    }

    [Fact]
    public void FactsAndChangesAreEqualWhenTheyHoldTheSameItemsInTheSameOrder()
    {
        var customer = new ShapeFact(Create.Request().Then("customer"), Facet.Of(FacetKind.Property));
        var status = new ShapeFact(Create.Response("201").Then("status"), Facet.Of(FacetKind.Property));

        Assert.True(new ShapeFacts([customer, status]).Equals(new ShapeFacts([customer, status])));
        Assert.False(new ShapeFacts([customer, status]).Equals(new ShapeFacts([status, customer])));
        Assert.False(new ShapeFacts([customer]).Equals(null));

        var changed = new ClassifiedChanges([new ClassifiedChange(new ContractChange(customer, ChangeSign.Added), ChangeVerdict.Compatible)]);
        var same = new ClassifiedChanges([new ClassifiedChange(new ContractChange(customer, ChangeSign.Added), ChangeVerdict.Compatible)]);
        Assert.True(changed.Equals(same));
        Assert.False(changed.Equals(new ClassifiedChanges([])));
        Assert.False(changed.Equals(null));
    }
}
