using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.FirstLaunch;

/// <summary>Ports SetupAuthorTest.java: a first launch is run by a named person (E5.6, §11 Audit).</summary>
public sealed class SetupAuthorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void AFirstLaunchIsRunByANamedPerson(string? name) =>
        Assert.Throws<ArgumentException>(() => new SetupAuthor(name));

    [Fact]
    public void TheAuthorKeepsTheName() =>
        Assert.Equal("nadia", new SetupAuthor("nadia").Name);
}
