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
            + "  score        Count the points of an OpenAPI or AsyncAPI contract, for the\n"
            + "                 agents and for the humans, and list what to correct to earn\n"
            + "                 more, by the grid of every Foundry. Nothing is sent nor kept.\n"
            + "                 Exit code 0 however few the points, 1 for a contract that\n"
            + "                 cannot be read, 64 for a command it does not accept.\n"
            + "  traffic      Import a HAR file into the traffic of the team space, as the\n"
            + "                 Sources screen does.\n"
            + "  divergences  List the divergences between the contracts and their traffic;\n"
            + "                 exit code 2 when there is one.\n"
            + "  workflows    Build the Arazzo workflows of the traffic (--from-traffic), or\n"
            + "                 give the steps of an Arazzo document their examples (--arazzo).\n"
            + "  correction   Preview the corrected version of an audited contract; --open\n"
            + "                 opens its pull request.\n"
            + "  pr           Open the pull request of a proposal onto a repository.\n"
            + "  client       The typed clients of the APIs of the catalogue, generated by\n"
            + "                 Kiota.\n"
            + "  apis         List the APIs of the catalogue you may see: name, version,\n"
            + "                 protocol, team and dated contract / traffic divergences; an\n"
            + "                 API without owner shows neither team nor divergences. Exit\n"
            + "                 code 0 for a list, even empty, 1 when Foundry gives none, 64\n"
            + "                 for a command it does not accept.\n"
            + "  call         Call an operation of an API of the catalogue on its mock, or on\n"
            + "                 its recette with --target recette; without an operation, list\n"
            + "                 those of the API with their arguments. Exit code 0 for a\n"
            + "                 success, 1 when the call is not sent, 2 for an error the\n"
            + "                 contract declares, 3 for an answer it does not declare or a\n"
            + "                 service that is not available.\n"
            + "  agent-doc    Write one short Markdown sheet per group of operations of an\n"
            + "                 API, to give to an agent: the command of each operation, its\n"
            + "                 arguments with their allowed values, its errors, the mock as\n"
            + "                 the default target and the rule for writing outside it. No\n"
            + "                 token, secret nor address is in them. Exit code 0 once\n"
            + "                 written, 1 when the API or its operations cannot be described,\n"
            + "                 3 when Foundry does not answer.\n"
            + "  migrate      List the lines of this repository that a breaking change of a\n"
            + "                 version of an API touches, the version its typed client is\n"
            + "                 moved to, each with the fix its published migration guide\n"
            + "                 gives; nothing is written here without --apply. The .NET SDK\n"
            + "                 of this machine compiles a copy of your code against the new\n"
            + "                 client, without running it. Exit code 0 for a list, even with\n"
            + "                 calls to change, 1 when none could be made, 64 for a command\n"
            + "                 it does not accept.\n",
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
