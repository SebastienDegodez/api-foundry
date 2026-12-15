using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.UnitTest.ContractAudits.ContractFixtures;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>What <c>foundry generate</c> reminds of: the expected errors a contract does not declare (E1.9).</summary>
public sealed class ListUndeclaredErrorsUseCaseTests
{
    private static readonly Site GetClaim = Site.Operation(new OperationKey("GET /claims/{claimId}"));

    [Fact]
    public void ListsEachExpectedErrorNotDeclaredInStatusOrderAndTakesARangeAsDeclaringIt()
    {
        var outline = Outline(
            [
                Operation(PostOrders, 8, [OperationTrait.ConstrainedBody, OperationTrait.Authenticated, OperationTrait.ScopedAuthorization], "201", "401"),
                Operation(GetClaim, 20, [OperationTrait.IdentifiedResource, OperationTrait.Authenticated], "200", "4XX"),
            ],
            [],
            [],
            []);

        var undeclared = new ListUndeclaredErrorsUseCase(new Outlines(_ => outline)).List("contrat");

        Assert.Equal([new UndeclaredErrorViewModel("POST /orders", "400"), new UndeclaredErrorViewModel("POST /orders", "403")], undeclared);
    }

    [Fact]
    public void AContractTheAuditCannotReadListsNone()
    {
        var unreadable = new Outlines(_ => throw new ContractNotReadableException(ContractNotReadableReason.NotOpenApi));

        Assert.Empty(new ListUndeclaredErrorsUseCase(unreadable).List("swagger: '2.0'"));
    }

    private sealed class Outlines(Func<string, ContractOutline> outline) : IContractOutlines
    {
        public ContractOutline Outline(string content) => outline(content);
    }
}
