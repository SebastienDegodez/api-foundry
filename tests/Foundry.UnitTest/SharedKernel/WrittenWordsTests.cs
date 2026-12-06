using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The words a team configuration, a forge and a glob are written with, and what they refuse.</summary>
public sealed class WrittenWordsTests
{
    private static readonly string[] Addresses = ["http://microcks.local", "https://microcks.local"];

    [Fact]
    public void AnExamplesModeIsTheOneAConfigurationNamesAndCompleteWhenItNamesNone()
    {
        Assert.Equal(["required-only", "complete"], new[] { ExamplesMode.RequiredOnly, ExamplesMode.Complete }.Select(mode => mode.Text));
        Assert.Equal(ExamplesMode.Complete, ExamplesMode.Configured(null));
        Assert.Equal(ExamplesMode.RequiredOnly, ExamplesMode.Configured("required-only"));
        Assert.Equal("full", Assert.Throws<ExamplesModeNotSupportedException>(() => ExamplesMode.Configured("full")).Mode);
    }

    [Fact]
    public void ADeliveryChannelIsWrittenAsItsNameAndOnlyPullRequestsNeedTheGitHubApp()
    {
        Assert.Equal(["pull-requests", "zip"], new[] { DeliveryChannel.PullRequests, DeliveryChannel.Zip }.Select(channel => channel.Identifier));
        Assert.Equal([true, false], [DeliveryChannel.PullRequests.RequiresGitHubApp, DeliveryChannel.Zip.RequiresGitHubApp]);
        Assert.Equal(DeliveryChannel.Zip, DeliveryChannel.Named("zip"));
        Assert.Throws<DeliveryChannelNotSupportedException>(() => DeliveryChannel.Named("mail"));
    }

    [Fact]
    public void MicrocksIsReachedOverHttpOrHttpsOnly()
    {
        Assert.Equal(["http", "https"], Addresses.Select(address => MicrocksLink.Of(address, "foundry").Address.Scheme));
        Assert.Throws<MicrocksAddressInvalidException>(() => MicrocksLink.Of("ftp://microcks.local", "foundry"));
    }

    [Fact]
    public void ANameThatIsAbsentIsRefusedAsTheWordNull()
    {
        Assert.Equal("null", Assert.Throws<RepositoryLocationInvalidException>(() => GitNames.Segments(null, 1)).Text);
        Assert.Equal("null", Assert.Throws<RepositoryLocationInvalidException>(() => Forge.Named(null)).Text);
        Assert.Equal("null", Assert.Throws<RepositoryLocationInvalidException>(() => new RepositoryScope(Forge.GitHub, null)).Text);
        Assert.Equal(["null", "null"], [Forge.GitHub.Normalized(null), Forge.AzureDevOps.Normalized(null)]);
    }

    [Theory]
    [InlineData("{a,b")]
    [InlineData("{a,{b}}")]
    public void AGroupLeftOpenOrHoldingAGroupIsRefusedForItsReason(string pattern) =>
        Assert.Equal(FileGlob.GroupNotClosed, Assert.Throws<ArgumentException>(() => FileGlob.Of(pattern, 10)).Message);

    [Fact]
    public void AClassLeftOpenIsRefusedForItsReasonAndADoubleStarIsOneToken()
    {
        Assert.Equal(GlobReader.ClassNotClosed, Assert.Throws<ArgumentException>(() => new GlobReader("a[b").Tokens()).Message);
        Assert.Equal(3, new GlobReader("**/*").Tokens().Count);
    }
}
