using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

public sealed class TeamSpaceIdTest
{
    [Theory]
    [InlineData("claims-team")]
    [InlineData("7-payments")]
    [InlineData("a")]
    public void Accepts_a_slug_starting_with_a_letter_or_a_digit(string text)
    {
        Assert.Equal(text, new TeamSpaceId(text).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-claims")]
    [InlineData("Claims")]
    [InlineData("claims_team")]
    [InlineData("claims team")]
    [InlineData("claims/../payments")]
    public void Refuses_any_other_text_with_its_reason(string text)
    {
        var refusal = Assert.Throws<ArgumentException>(() => new TeamSpaceId(text));

        Assert.StartsWith(TeamSpaceId.NotATeamSpace, refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_no_text()
    {
        Assert.False(TeamSpaceId.IsTeamSpace(null));
    }
}
