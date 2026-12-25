using Foundry.Infrastructure.ClientGeneration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>The entry a regeneration writes in the changelog of an SDK (EP-007): <see cref="SdkChangelog"/>.</summary>
public sealed class SdkChangelogTests
{
    private static readonly string[] Held = ["Contrat `a` `2`.", string.Empty, "- Ajouté : `b`"];
    private static readonly string[] Next = ["Contrat `a` `3`.", string.Empty, "- Ajouté : `c`"];

    [Theory]
    [InlineData(null, "# Changelog\n\n## 1.1.0\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n")]
    [InlineData("", "## 1.1.0\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n")]
    [InlineData("# Notes", "# Notes\n\n## 1.1.0\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n")]
    [InlineData("# C\r\n\r\n## 1.0.0\r\n", "# C\r\n\r\n## 1.1.0\r\n\r\nContrat `a` `2`.\r\n\r\n- Ajouté : `b`\r\n\r\n## 1.0.0\r\n")]
    [InlineData("```\n## x\n```\n<!--\n## y\n-->\n<!-- z -->\n~~~\n## w\n~~~\n## 1.0.0", "```\n## x\n```\n<!--\n## y\n-->\n<!-- z -->\n~~~\n## w\n~~~\n\n## 1.1.0\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n\n## 1.0.0")]
    public void The_entry_is_written_before_the_first_one(string? text, string written) => Assert.Equal(written, new SdkChangelog(text).Headed("## 1.1.0", Held));

    [Fact]
    public void The_entry_of_the_pull_request_is_replaced_the_teams_lines_kept()
    {
        const string Main = "# C\n\n## 1.0.0\n\n- x\n";
        var branch = new SdkChangelog("# C\n\n## 1.1.0 (juin)\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n- De l'équipe\n\n## 1.0.0\n\n- x\n");

        Assert.Equal("# C\n\n## 1.2.0\n\nContrat `a` `3`.\n\n- Ajouté : `c`\n\n- De l'équipe\n\n## 1.0.0\n\n- x\n", branch.Replaced(Held, new SdkChangelog(Main), "## 1.2.0", Next));
        Assert.Equal("# C\n\n## 1.1.0 (juin)\n\n- De l'équipe\n\n## 1.0.0\n\n- x\n", branch.Withdrawn(Held, new SdkChangelog(Main)));
    }

    [Fact]
    public void An_entry_the_team_removed_is_written_again_and_never_taken_for_one_of_the_main_branch()
    {
        // The main branch tells the same contract: a former regeneration, by another Kiota.
        const string Main = "## 1.0.1\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n";
        var branch = new SdkChangelog(Main);

        Assert.Equal("## 1.2.0\n\nContrat `a` `3`.\n\n- Ajouté : `c`\n\n" + Main, branch.Replaced(Held, new SdkChangelog(Main), "## 1.2.0", Next));
        Assert.Equal(Main, branch.Withdrawn(Held, new SdkChangelog(Main)));
    }

    [Fact]
    public void An_entry_the_team_added_nothing_to_is_withdrawn_whole() =>
        Assert.Equal("# C\n\n## 1.0.0\n", new SdkChangelog("# C\n\n## 1.1.0\n\nContrat `a` `2`.\n\n- Ajouté : `b`\n\n## 1.0.0\n").Withdrawn(Held, new SdkChangelog("# C\n\n## 1.0.0\n")));
}
