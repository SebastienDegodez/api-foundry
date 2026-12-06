using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;

namespace Foundry.UnitTest.AiAdapters;

/// <summary>The team spaces an instance setting enables a provider for (E4.5): <c>*</c>, or team spaces separated by commas.</summary>
public sealed class ConfiguredSpacesTests
{
    private const string Setting = "foundry.ai.openai.spaces";

    [Fact]
    public void AStarIsEveryTeamSpace() => Assert.Equal(EnabledSpaces.Every(), ConfiguredSpaces.Of(Setting, " * "));

    [Fact]
    public void NamesAreTheTeamSpacesNamedOnce() =>
        Assert.Equal(
            EnabledSpaces.Only([new TeamSpaceId("payments-team"), new TeamSpaceId("claims-team")]),
            ConfiguredSpaces.Of(Setting, "payments-team, claims-team,,payments-team"));

    [Fact]
    public void NothingIsNoTeamSpace()
    {
        Assert.Equal(EnabledSpaces.Only([]), ConfiguredSpaces.Of(Setting, ""));
        Assert.Equal(EnabledSpaces.Only([]), ConfiguredSpaces.Of(Setting, null));
    }

    [Fact]
    public void AnEntryThatIsNotATeamSpaceStopsTheStartNamingTheSetting()
    {
        var refused = Assert.Throws<ArgumentException>(() => ConfiguredSpaces.Of(Setting, "payments-team, Claims Team"));

        Assert.Contains(Setting, refused.Message, StringComparison.Ordinal);
        Assert.Contains("Claims Team", refused.Message, StringComparison.Ordinal);
    }
}
