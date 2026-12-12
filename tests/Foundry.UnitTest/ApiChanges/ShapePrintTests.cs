using Foundry.Domain.Catalogue;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using ContractPrint = Foundry.Domain.Catalogue.ContractPrint;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The print of a contract's shape (FR-301, NFR-03): a version proposed with the shape and the version of the version in
/// force, whatever the order of its facts, has its print, so it proposes nothing.
/// </summary>
public sealed class ShapePrintTests
{
    private static readonly FactPlace Refunds = FactPlace.Of(new OperationKey("POST /refunds"));
    private static readonly ShapeFact Operation = new(Refunds, Facet.Of(FacetKind.Operation));
    private static readonly ShapeFact Reason = new(Refunds.Response("201").Then("body").Then("reason"), Facet.Of(FacetKind.Property));

    [Fact]
    public void The_same_facts_and_the_same_version_have_the_same_print_and_propose_nothing()
    {
        var inForce = ShapePrint.Of(new ContractShape(new ContractVersion("3.0.0"), new ShapeFacts([Operation, Reason])));
        var proposed = ShapePrint.Of(new ContractShape(new ContractVersion("3.0.0"), new ShapeFacts([Reason, Operation])));

        Assert.Equal(inForce, proposed);
        Assert.True(new ComparisonPrint(new ContractPrint(inForce.Digest), new ContractPrint(proposed.Digest)).ProposesNothing());
    }
}
