using Foundry.Application.ImportedApis;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ApiDeletions;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Visibility;

/// <summary>What hiding the private APIs (A5.3) leaves as it was: the owners of the others, over the ports the modules compose.</summary>
public sealed class OwnersBesidePrivateApisTest
{
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task An_API_of_events_is_still_listed_with_its_team()
    {
        using var host = new CatalogueOfTheModules(SignedInUser.MemberOf(Orders.Value), "payments-team=acme/payments-api");
        host.HoldsEvents("Payment Events", "1.0.0", "acme/payments-api", new ContractDocument("asyncapi.yaml", "asyncapi: 2.6.0"));

        var listed = await host.Port<ListImportedApisUseCase>().ListAsync(ImportedApiKinds.Events, TestContext.Current.CancellationToken);

        Assert.Equal([Payments], Assert.Single(listed.Apis).Owner.Teams);
    }

    [Fact]
    public void An_API_assigned_to_an_archived_space_still_has_no_owner_once_the_private_ones_are_left_out()
    {
        var refunds = ApiIdentity.Of("Refunds API", "1.0.0");
        var fraud = new ApiName("Fraud Scoring API");
        var archived = new ArchivedSpaces(new Dictionary<TeamSpaceId, int> { [Payments] = 1 }, [Payments]);
        var assigned = new AssignedApis(new Dictionary<ApiName, TeamSpaceId> { [refunds.Name] = Payments, [fraud] = Payments }, archived);

        var told = assigned.Without(new HashSet<ApiName> { fraud });

        Assert.Throws<ApiWithoutOwnerException>(() => told.RequireLeftTo(Orders, refunds));
    }
}
