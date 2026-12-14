using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The usage help and the refusals of the commands are, byte for byte, the golden outputs (picocli's layout), in the language
/// of <c>LANG</c>. The root help is not frozen: it lists the commands there are (<c>generate</c> waits for the core it runs).
/// </summary>
public sealed class UsageHelpTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task The_help_of_audit_is_the_golden_one(string language)
    {
        var run = await CliRun.In(language == "fr" ? CliRun.French : CliRun.English, "audit", "--help");

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(Golden("audit-help." + language + ".txt"), Encoding.UTF8.GetBytes(run.Output));
    }

    public static TheoryData<string, string> Helps => new()
    {
        { "review-help", "review" },
        { "review-list-help", "review list" },
        { "review-accept-help", "review accept" },
        { "review-correct-help", "review correct" },
        { "review-reject-help", "review reject" },
        { "review-approve-help", "review approve" },
        { "review-download-help", "review download" },
        { "review-describe-help", "review describe" },
        { "review-preview-help", "review preview" },
        { "traffic-help", "traffic" },
        { "divergences-help", "divergences" },
        { "workflows-help", "workflows" },
        { "correction-help", "correction" },
        { "pr-help", "pr" },
    };

    [Theory]
    [MemberData(nameof(Helps))]
    public async Task The_help_of_every_command_is_the_golden_one_in_both_languages(string golden, string command)
    {
        foreach (var language in new[] { "en", "fr" })
        {
            var run = await CliRun.In(language == "fr" ? CliRun.French : CliRun.English, [.. command.Split(' '), "--help"]);

            Assert.Equal(0, run.ExitCode);
            Assert.Equal(Golden(golden + "." + language + ".txt"), Encoding.UTF8.GetBytes(run.Output));
        }
    }

    public static TheoryData<string, string[]> Refusals => new()
    {
        { "review-missing-command", ["review"] },
        { "review-correct-missing-options", ["review", "correct", "--proposal", "p-1"] },
        { "pr-missing-options", ["pr"] },
        { "workflows-missing-contract", ["workflows"] },
        { "review-accept-item-not-a-number", ["review", "accept", "--proposal", "p-1", "--item", "x"] },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task The_refusal_of_a_command_line_is_followed_by_the_usage_of_its_command(string golden, string[] arguments)
    {
        var run = await CliRun.Of(arguments);

        Assert.Equal(64, run.ExitCode);
        Assert.Equal(Golden(golden + ".en.txt"), Encoding.UTF8.GetBytes(run.Errors));
    }

    [Fact]
    public async Task The_refusal_of_a_missing_contract_is_followed_by_the_help()
    {
        var run = await CliRun.Of("audit");

        Assert.Equal(64, run.ExitCode);
        Assert.Equal(Golden("audit-missing-contract.en.txt"), Encoding.UTF8.GetBytes(run.Errors));
    }

    [Fact]
    public async Task The_root_help_lists_the_commands_there_are()
    {
        var run = await CliRun.Of("--help");

        Assert.Equal(
            "Usage: foundry [-hV] [COMMAND]\n"
            + "API Foundry: examples and contracts kept up to date in your pipeline.\n"
            + "  -h, --help      Show this help message and exit.\n"
            + "  -V, --version   Print version information and exit.\n"
            + "Commands:\n"
            + "  generate     API Foundry: examples and contracts kept up to date in your\n"
            + "                 pipeline.\n"
            + "  review       Decide on a proposal of the shared Foundry instance, as on the\n"
            + "                 Review screen.\n"
            + "  audit        API Foundry: examples and contracts kept up to date in your\n"
            + "                 pipeline.\n"
            + "  traffic      Import a HAR file into the traffic of the team space, as the\n"
            + "                 Sources screen does.\n"
            + "  divergences  List the divergences between the contracts and their traffic;\n"
            + "                 exit code 2 when there is one.\n"
            + "  workflows    Build the Arazzo workflows of the traffic (--from-traffic), or\n"
            + "                 give the steps of an Arazzo document their examples (--arazzo).\n"
            + "  correction   Preview the corrected version of an audited contract; --open\n"
            + "                 opens its pull request.\n"
            + "  pr           Open the pull request of a proposal onto a repository.\n",
            run.Output);
    }

    [Fact]
    public async Task A_description_longer_than_its_column_is_wrapped_under_it()
    {
        var run = await CliRun.Of("audit", "--help");

        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }

    private static byte[] Golden(string name) => File.ReadAllBytes(Path.Combine(CliRun.Workspace, "golden", "cli", name));
}
