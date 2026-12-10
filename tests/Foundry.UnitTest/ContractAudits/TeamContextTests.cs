using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ContractAudits;

/// <summary>Ports BoundRepositoriesTest, RepositoryOwnersTest, TeamSetupTest and ContractLocationTest.</summary>
public sealed class TeamContextTests
{
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    private static readonly BoundRepositories PaymentsRepositories = new(
        [new RepositoryScope(Forge.GitHub, "payments/*"), new RepositoryScope(Forge.GitHub, "shared/catalog")]);

    private static readonly ContractSource Contracts = new(OrderApi, new ContractFilePattern("**/openapi.yaml"));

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
    [InlineData("Payments/Order-API")]
    public void AGitHubScopeIsKeptInLowerCase(string pattern)
    {
        Assert.Equal(pattern.ToLowerInvariant(), new RepositoryScope(Forge.GitHub, pattern).Pattern);
    }

    [Fact]
    public void NoBindingLeavesTheRepositoryCommon()
    {
        Assert.Equal(ApiOwner.Common(), RepositoryOwners.None().OwnerOf(OrderApi));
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
    [InlineData("ftp://microcks.preprod.local")]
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
}
