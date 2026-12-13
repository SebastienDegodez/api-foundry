using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The changes of a comparison grouped by operation (FR-301): each operation keeps the order of its first change, and is
/// named by the <c>operationId</c> the proposed contract gives, else the one of the contract in force, else by its verb and
/// path; nothing is grouped when <c>diff.classifier v1</c> could not compare the two texts.
/// </summary>
public sealed class ChangedOperationsTests
{
    private static readonly OperationKey Refunds = new("POST /refunds");
    private static readonly OperationKey Payments = new("GET /payments");

    [Fact]
    public void Changes_are_grouped_by_operation_in_the_order_of_their_first_change()
    {
        var changes = ChangedOperations.ClassifiedBy(new Classification("breaking"), () =>
            [
                new ComparedChange(Refunds, Change("reason")),
                new ComparedChange(Payments, Change("id")),
                new ComparedChange(Refunds, Change("amount")),
            ],
            []);

        Assert.Equal([Refunds, Payments], changes.Select(operation => operation.Name.Key));
        Assert.Equal([2, 1], changes.Select(operation => operation.Changes.Count()));
    }

    [Fact]
    public void An_operation_is_named_by_the_operationId_of_the_proposed_contract_first()
    {
        var changes = ChangedOperations.ClassifiedBy(new Classification("risky"), () => [new ComparedChange(Refunds, Change("reason"))],
            [new NamedOperation(Refunds, new OperationId("refunds.legacy")), new NamedOperation(Refunds, new OperationId("refunds.create"))]);

        Assert.Equal("refunds.legacy", Assert.Single(changes).Name.Shown());
    }

    [Fact]
    public void An_operation_the_contracts_give_no_operationId_to_is_shown_by_its_verb_and_path()
    {
        var changes = ChangedOperations.ClassifiedBy(new Classification("risky"), () => [new ComparedChange(Payments, Change("id"))],
            [new NamedOperation(Payments, null)]);

        Assert.Equal(Payments.Value, Assert.Single(changes).Name.Shown());
    }

    [Fact]
    public void A_comparison_the_algorithm_could_not_make_groups_nothing_and_reads_no_change()
    {
        var read = false;

        var changes = ChangedOperations.ClassifiedBy(new Classification("unavailable"), () =>
        {
            read = true;
            return [new ComparedChange(Refunds, Change("reason"))];
        }, []);

        Assert.True(changes.Unavailable);
        Assert.Empty(changes);
        Assert.False(read);
    }

    private static OperationChange Change(string property) => new(
        new ChangeSite(
            new ChangePlace(new MessagePart("request"), [property]),
            new ChangeFacet(new ChangeKind("property"), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("compatible")));
}
