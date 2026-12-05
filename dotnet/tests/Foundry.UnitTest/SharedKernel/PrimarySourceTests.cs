using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.SharedKernel;

/// <summary>The primary source a team designates (E2.4, PRD §10): the repository unless Microcks. Port of PrimarySourceTest.java.</summary>
public sealed class PrimarySourceTests
{
    [Theory]
    [InlineData("microcks", "microcks")]
    [InlineData(" microcks ", "microcks")]
    [InlineData("git", "git")]
    [InlineData("Microcks", "microcks")]
    [InlineData("GIT", "git")]
    [InlineData("", "git")]
    public void MicrocksWhateverItsCaseDesignatesMicrocksAndAnythingElseTheRepository(string text, string identifier) =>
        Assert.Equal(identifier, PrimarySource.Designated(text).Identifier);

    [Fact]
    public void NamesASourceOrNone()
    {
        Assert.Same(PrimarySource.Git, PrimarySource.Named(" Git "));
        Assert.Null(PrimarySource.Named("gitlab"));
    }
}
