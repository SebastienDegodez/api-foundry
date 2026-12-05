using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>The constructor of the Java records <c>ImportedApi</c> and <c>OwnedApi</c>: a repository is listed once, the labels are copied.</summary>
public sealed class ImportedApiTests
{
    private static readonly RepositoryName Orders = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryName Shipping = new(Forge.GitHub, "shipping/order-api");

    [Fact]
    public void A_repository_named_twice_is_listed_once_in_the_order_it_was_first_named()
    {
        var imported = new ImportedApi(ApiIdentity.Of("Order API", "1.0"), [Shipping, Orders, Shipping], [], [Orders, Orders, Shipping, Orders]);

        Assert.Equal([Shipping, Orders], imported.Repositories);
        Assert.Equal([Orders, Shipping], imported.UnlinkedRepositories);
    }

    [Fact]
    public void The_labels_are_copied_so_that_the_caller_cannot_change_them()
    {
        List<string> labels = ["domain=orders"];
        var imported = new ImportedApi(ApiIdentity.Of("Order API", "1.0"), [], labels);
        var owned = new OwnedApi(ApiIdentity.Of("Order API", "1.0"), ApiOwner.Unknown(), labels);

        labels.Add("status=GA");

        Assert.Equal(["domain=orders"], imported.Labels);
        Assert.Equal(["domain=orders"], owned.Labels);
    }
}
