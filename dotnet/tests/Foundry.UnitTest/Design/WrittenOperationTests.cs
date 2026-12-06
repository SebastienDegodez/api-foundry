using Foundry.Domain.SharedKernel;
using Foundry.Domain.Design;
using static Foundry.UnitTest.Design.LifecycleContracts;

namespace Foundry.UnitTest.Design;

/// <summary>How a step of an existing Arazzo names the operation of the contract it calls (E3.8).</summary>
public sealed class WrittenOperationTests
{
    private static readonly WorkflowOperations Operations = new(
    [
        Operation("GET /orders", "listOrders", [], []),
        Operation("POST /orders", "orders.create", [], []),
        Operation("GET /orders~archive", "archive", [], []),
    ]);

    [Fact]
    public void AnOperationIdThatHoldsADotButNoSourceDescriptionIsTakenWhole() =>
        Assert.Equal(new OperationKey("POST /orders"), new WrittenOperation("orders.create", null).In(Operations)?.Key);

    [Fact]
    public void AnOperationPathNamesItsOperationEvenWhenAnotherOperationHasNoOperationId()
    {
        var operations = new WorkflowOperations(
        [
            new WorkflowOperation(new OperationKey("GET /ping"), Facts(Operation("GET /ping", "x", [], []))),
            Operation("POST /orders", "createOrder", [], []),
        ]);

        Assert.Equal(new OperationKey("POST /orders"), new WrittenOperation(null, "#/paths/~1orders/post").In(operations)?.Key);
    }

    [Fact]
    public void AnEscapedTildeOfAJsonPointerIsATildeOfTheOperationsPath() =>
        Assert.Equal(new OperationKey("GET /orders~archive"), new WrittenOperation(null, "#/paths/~1orders~0archive/get").In(Operations)?.Key);

    [Theory]
    [InlineData("#/paths/~1orders/POST")]
    [InlineData("#/paths/~1orders/Post")]
    [InlineData("#/paths/~1orders/fetch")]
    [InlineData("#/paths/orders/post")]
    public void AnOperationPathNamesTheVerbInLowerCaseAmongThoseOfOpenApiAfterASlash(string path) =>
        Assert.Null(new WrittenOperation(null, path).In(Operations));

    private static OperationFacts Facts(WorkflowOperation operation) =>
        operation.Facts with { Address = operation.Facts.Address with { Identifier = null } };
}
