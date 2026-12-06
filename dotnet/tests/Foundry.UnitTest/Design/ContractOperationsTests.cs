using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// A contract holds at least one operation and no operation key twice (docs/architecture/design.md, RestContract): the
/// reader never builds such a contract from the scenarios' documents. Port of ContractOperationsTest.java.
/// </summary>
public sealed class ContractOperationsTests
{
    private static readonly OperationKey ListPastries = new("GET /pastry");
    private static readonly OperationKey ReadPastry = new("GET /pastry/{name}");

    [Fact]
    public void RefusesAContractThatDeclaresNoOperation() =>
        Assert.Throws<ContractWithoutOperationException>(() => new ContractOperations([]));

    [Fact]
    public void RefusesAContractThatDeclaresAnOperationTwice()
    {
        var refusal = Assert.Throws<DuplicateOperationException>(() => new ContractOperations(
            [Operation(ListPastries), Operation(ReadPastry), Operation(ReadPastry)]));

        Assert.Equal(ReadPastry, refusal.Operation);
    }

    private static ContractOperation Operation(OperationKey key) =>
        new(key, new OperationSpecification(
            new RequestSpecification(ParameterSpecifications.None(), null), new ResponseSpecifications([])));
}
