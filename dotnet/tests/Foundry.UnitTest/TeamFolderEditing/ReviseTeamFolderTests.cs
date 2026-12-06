using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>Port of ReviseTeamFolderTest.java.</summary>
public sealed class ReviseTeamFolderTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    private readonly InMemoryTeamFolderTexts folder = new();
    private readonly ReviseTeamFolder revise;

    public ReviseTeamFolderTests()
    {
        revise = new ReviseTeamFolder(folder);
    }

    // The web page sends \n endings: a CRLF dictionary keeps its own
    [Fact]
    public void WritesAnEditedDictionaryWithTheLineEndingsOfItsFile()
    {
        folder.Dictionary(Team, "pastry-names.csv", "name\r\nEclair\r\n");

        var revision = revise.Dictionary(Team, "pastry-names.csv", "name\nEclair\nParis-Brest\n");

        Assert.Equal("name\r\nEclair\r\nParis-Brest\r\n", revision.Revised);
        Assert.Equal("name\r\nEclair\r\n", revision.Current);
    }

    [Fact]
    public void ABlankDictionaryNameIsADictionaryNotFound()
    {
        var refused = Assert.Throws<DictionaryNotFoundException>(() => revise.Dictionary(Team, " ", "name\nEclair\n"));

        Assert.Equal(" ", refused.Name);
    }

    [Fact]
    public void ADictionaryTheTeamSpaceDoesNotHaveIsNotFound() =>
        Assert.Equal("iban-fr.csv",
            Assert.Throws<DictionaryNotFoundException>(() => revise.Dictionary(Team, "iban-fr.csv", "payment.iban\nFR76\n")).Name);

    // Revising an empty text would replace the whole file
    [Fact]
    public void AThresholdIsNotRevisedWithoutAConfigurationOfTheTeamSpace() =>
        Assert.Throws<ConfigurationNotFoundException>(() => revise.ConfidenceThreshold(Team, "0.90"));
}
