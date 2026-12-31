using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.ImportedApis;
using Foundry.Application.Proposal;
using Foundry.Domain.Catalogue;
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

    [Theory]
    [InlineData("deleted")]
    [InlineData("without owner")]
    public async Task A_private_API_deleted_or_without_owner_is_told_to_no_team_and_its_contract_is_admitted(string now)
    {
        using var host = new CatalogueOfTheModules(SignedInUser.MemberOf(Orders.Value), "payments-team=acme/payments-api");
        var fraud = ApiIdentity.Of("Fraud Scoring API", "1.0.0");
        host.Holds(fraud.Name.Value, fraud.Version.Value, "acme/payments-api");
        await host.Port<IApiVisibilityJournalGateway>().RecordAsync(fraud.Name, new VisibilityDecisionId(Guid.NewGuid()),
            new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), host.Clock.Now)), Stop);
        if (now == "deleted")
        {
            await host.Port<IApiDeletionJournalGateway>().RecordAsync(new ApiDeletionDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(
                held.Delete(fraud.Name, ApiOwner.Of([Payments]), new OutsideReaders([], []), new ApiDeletionTrace("Nadia", host.Clock.Now))), Stop);
        }
        else
        {
            host.Holds(fraud.Name.Value, fraud.Version.Value, "acme/unbound-api");
        }

        await host.ReadsMicrocksAsync(1);

        var contract = new ContractDocument("openapi.yaml",
            "openapi: 3.0.3\ninfo: { title: Fraud Scoring API, version: 1.0.0 }\npaths: { /scores: { get: { responses: { '200': { description: ok } } } } }\n");
        await host.Port<IContractOwners>().RequireChangeOfAsync(Orders, contract, Stop);
        Assert.Contains(fraud.Name, await host.Port<IPrivateApis>().PrivateToOthersThanAsync(Payments, Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;
}
