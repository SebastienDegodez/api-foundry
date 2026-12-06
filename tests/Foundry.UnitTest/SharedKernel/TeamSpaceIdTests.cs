using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>A team space names one team folder and no other (context-map.md § Shared kernel). Port of TeamSpaceIdTest.java.</summary>
public sealed class TeamSpaceIdTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-team")]
    [InlineData("Payments")]
    [InlineData("../claims-team")]
    [InlineData("payments team")]
    [InlineData("payments/team")]
    [InlineData("équipe")]
    public void AnythingElseIsRefused(string? text) => Assert.Throws<ArgumentException>(() => new TeamSpaceId(text!));

    [Fact]
    public void ASlugIsATeamSpace() => Assert.True(TeamSpaceId.IsTeamSpace("payments-team"));
}
