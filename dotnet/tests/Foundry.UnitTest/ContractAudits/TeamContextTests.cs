using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports BoundRepositoriesTest, RepositoryOwnersTest, TeamSetupTest and ContractLocationTest.</summary>
public sealed class TeamContextTests
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Orders = new("orders-team");
    private static readonly TeamSpaceId Shared = new("shared-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    private static readonly BoundRepositories PaymentsRepositories = new(
        [new RepositoryScope(Forge.GitHub, "payments/*"), new RepositoryScope(Forge.GitHub, "shared/catalog")]);

    private static readonly ContractSource Contracts = new(OrderApi, new ContractFilePattern("**/openapi.yaml"));

    [Theory]
    [InlineData("payments/order-api", true)]
    [InlineData("payments/refunds", true)]
    [InlineData("shared/catalog", true)]
    [InlineData("shared/other", false)]
    [InlineData("claims/claims-api", false)]
    [InlineData("payments-team/order-api", false)]
    public void ARepositoryIsReachedOnlyWhenAScopeCoversIt(string repository, bool covered)
    {
        Assert.Equal(covered, PaymentsRepositories.Covers(new RepositoryName(Forge.GitHub, repository)));
    }

    [Fact]
    public void AScopeCoversOnlyItsOwnForge()
    {
        Assert.False(new RepositoryScope(Forge.AzureDevOps, "payments/order-api/*").Covers(OrderApi));
    }

    [Fact]
    public void NoBindingReachesNothing()
    {
        Assert.False(BoundRepositories.None().Covers(OrderApi));
        var refusal = Assert.Throws<RepositoryNotReachedException>(() => BoundRepositories.None().RequireCovers(OrderApi));
        Assert.Equal(OrderApi, refusal.Repository);
        PaymentsRepositories.RequireCovers(OrderApi);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("../*")]
    [InlineData("payments/../claims")]
    [InlineData("")]
    [InlineData("payments")]
    [InlineData("payments/order-api/extra")]
    [InlineData("payments/order-api/*")]
    public void AScopeThatIsNotGitNamesOrOfAnotherNumberOfSegmentsIsRefused(string pattern)
    {
        Assert.Throws<RepositoryLocationInvalidException>(() => new RepositoryScope(Forge.GitHub, pattern));
    }

    [Theory]
    [InlineData("contoso/Payments")]
    [InlineData("contoso")]
    [InlineData("contoso/Payments/order-api/*")]
    [InlineData("contoso/Payments/order-api/extra")]
    public void AnAzureDevOpsScopeOfAnotherNumberOfSegmentsIsRefused(string pattern)
    {
        Assert.Throws<RepositoryLocationInvalidException>(() => new RepositoryScope(Forge.AzureDevOps, pattern));
    }

    [Theory]
    [InlineData("payments/*")]
    [InlineData("payments/order-api")]
    [InlineData("Payments/Order-API")]
    public void AGitHubScopeIsKeptInLowerCase(string pattern)
    {
        Assert.Equal(pattern.ToLowerInvariant(), new RepositoryScope(Forge.GitHub, pattern).Pattern);
    }

    [Fact]
    public void TheRepositoryBoundByNameBelongsToItsTeamWhateverTheOrder()
    {
        var owners = new RepositoryOwners([Binding(Orders, "payments/order-api"), Binding(Payments, "payments/*"), Binding(Shared, "other/*")]);

        Assert.Equal(ApiOwner.Of([Orders]), owners.OwnerOf(OrderApi));
        Assert.Equal(ApiOwner.Of([Payments]), owners.OwnerOf(new RepositoryName(Forge.GitHub, "payments/claims-api")));
    }

    [Fact]
    public void TwoTeamsBoundAsNarrowlyBothOwnTheRepository()
    {
        var owners = new RepositoryOwners([Binding(Payments, "payments/order-api"), Binding(Orders, "payments/order-api"), Binding(Shared, "payments/*")]);

        Assert.Equal([Orders, Payments], owners.OwnerOf(OrderApi).Teams);
    }

    [Fact]
    public void NoBindingLeavesTheRepositoryCommon()
    {
        Assert.Equal(ApiOwner.Common(), RepositoryOwners.None().OwnerOf(OrderApi));
    }

    [Fact]
    public void OnGitHubTheCaseOfABindingOrARepositoryNeverChangesItsOwner()
    {
        var owners = new RepositoryOwners([Binding(Orders, "Payments/Order-API"), Binding(Payments, "PAYMENTS/*")]);

        Assert.Equal(ApiOwner.Of([Orders]), owners.OwnerOf(new RepositoryName(Forge.GitHub, "payments/ORDER-api")));
        Assert.Equal(ApiOwner.Of([Payments]), owners.OwnerOf(new RepositoryName(Forge.GitHub, "Payments/Claims")));
    }

    [Fact]
    public void OnAzureDevOpsTheCaseOfABindingOrARepositoryNeverChangesItsOwner()
    {
        var owners = new RepositoryOwners(
            [AzureDevOps(Orders, "Contoso/Payments/Order-API"), AzureDevOps(Payments, "CONTOSO/payments/*"), AzureDevOps(Shared, "contoso/*")]);

        Assert.Equal(ApiOwner.Of([Orders]), owners.OwnerOf(new RepositoryName(Forge.AzureDevOps, "contoso/PAYMENTS/order-api")));
        Assert.Equal(ApiOwner.Of([Payments]), owners.OwnerOf(new RepositoryName(Forge.AzureDevOps, "Contoso/Payments/claims-api")));
        Assert.Equal(ApiOwner.Of([Shared]), owners.OwnerOf(new RepositoryName(Forge.AzureDevOps, "ContoSo/Shipping/shipping-api")));
        Assert.Equal(ApiOwner.Common(), owners.OwnerOf(new RepositoryName(Forge.AzureDevOps, "fabrikam/Payments/order-api")));
    }

    [Fact]
    public void ABindingNeverCoversARepositoryOfAnotherForge()
    {
        var owners = new RepositoryOwners([Binding(Payments, "payments/*"), AzureDevOps(Orders, "payments/order-api/*")]);
        var onAzure = new RepositoryName(Forge.AzureDevOps, "payments/order-api/order-api");

        Assert.Equal(ApiOwner.Of([Orders]), owners.OwnerOf(onAzure));
        Assert.Equal(ApiOwner.Of([Payments]), owners.OwnerOf(OrderApi));
        Assert.Equal(ApiOwner.Common(), new RepositoryOwners([Binding(Payments, "payments/*")]).OwnerOf(onAzure));
    }

    [Fact]
    public void PullRequestsNeedTheGitHubAppAndZipDoesNot()
    {
        Assert.Equal(DeliveryChannel.PullRequests, DeliveryChannel.Named("pull-requests"));
        Assert.Equal(DeliveryChannel.Zip, DeliveryChannel.Named("zip"));
        Assert.True(Setup(DeliveryChannel.PullRequests, null).RequiresGitHubApp());
        Assert.False(Setup(DeliveryChannel.Zip, null).RequiresGitHubApp());
        var onAzure = new ContractSource(new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api"), new ContractFilePattern("**/openapi.yaml"));
        Assert.False(new TeamSetup(onAzure, new DeliveryPlan(DeliveryChannel.PullRequests, null)).RequiresGitHubApp());
    }

    [Theory]
    [InlineData("")]
    [InlineData("email")]
    [InlineData("ZIP")]
    public void AnotherDeliveryIsRefused(string delivery)
    {
        Assert.Equal(delivery, Assert.Throws<DeliveryChannelNotSupportedException>(() => DeliveryChannel.Named(delivery)).Value);
    }

    [Fact]
    public void ASpaceWithoutMicrocksLinkWorksWithoutMicrocks()
    {
        var link = MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader");

        Assert.True(Setup(DeliveryChannel.Zip, null).WithoutMicrocks());
        Assert.False(Setup(DeliveryChannel.Zip, link).WithoutMicrocks());
        Assert.Equal(new Uri("https://microcks.preprod.local"), link.Address);
        Assert.Equal("foundry-reader", link.Account.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ftp://microcks.preprod.local")]
    [InlineData("microcks.preprod.local")]
    [InlineData("http://bad host")]
    public void MicrocksNeedsAnAbsoluteHttpAddress(string address)
    {
        Assert.Throws<MicrocksAddressInvalidException>(() => MicrocksLink.Of(address, "foundry-reader"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void MicrocksNeedsAServiceAccount(string account)
    {
        Assert.Throws<MicrocksAddressInvalidException>(() => MicrocksLink.Of("http://microcks:8080", account));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/openapi.yaml")]
    [InlineData("../secrets.yaml")]
    [InlineData("contracts/../../x.yaml")]
    [InlineData("contracts/")]
    [InlineData("openapi.yaml?ref=x")]
    public void AContractPathLeavingTheRepositoryIsRefused(string text)
    {
        Assert.Throws<RepositoryLocationInvalidException>(() => new ContractPath(text));
    }

    [Fact]
    public void ASetupStateAllowsTheSetupUnlessTheRepositoryConfiguresTheSpace()
    {
        Assert.True(SetupState.FirstLaunch.IsFirstLaunch());
        SetupState.SetUp.RequireSetupAllowed();
        Assert.Throws<TeamSpaceConfiguredInRepositoryException>(() => SetupState.ConfiguredInRepository.RequireSetupAllowed());
    }

    private static TeamSetup Setup(DeliveryChannel channel, MicrocksLink? microcks) => new(Contracts, new DeliveryPlan(channel, microcks));

    private static TeamBinding Binding(TeamSpaceId team, string pattern) => new(team, new RepositoryScope(Forge.GitHub, pattern));

    private static TeamBinding AzureDevOps(TeamSpaceId team, string pattern) => new(team, new RepositoryScope(Forge.AzureDevOps, pattern));
}
