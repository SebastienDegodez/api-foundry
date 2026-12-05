using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The usage help and the refusal of <c>foundry audit</c> are, byte for byte, those of the Java command line (picocli),
/// frozen in <c>docs/migration/golden/cli</c> by <c>scripts/migration/golden.sh</c>: the Java help takes its words from the
/// language of the JVM, here the one of <c>LANG</c>. The root help is not frozen: it lists only the commands that exist.
/// </summary>
public sealed class UsageHelpTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void The_help_of_audit_is_the_Java_one(string language)
    {
        var run = CliRun.In(language == "fr" ? CliRun.French : CliRun.English, "audit", "--help");

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(Golden("audit-help." + language + ".txt"), Encoding.UTF8.GetBytes(run.Output));
    }

    [Fact]
    public void The_refusal_of_a_missing_contract_is_the_Java_one_followed_by_the_help()
    {
        var run = CliRun.Of("audit");

        Assert.Equal(64, run.ExitCode);
        Assert.Equal(Golden("audit-missing-contract.en.txt"), Encoding.UTF8.GetBytes(run.Errors));
    }

    [Fact]
    public void The_root_help_has_the_layout_of_the_Java_one_with_the_commands_there_are()
    {
        var run = CliRun.Of("--help");

        Assert.Equal(
            "Usage: foundry [-hV] [COMMAND]\n"
            + "API Foundry: examples and contracts kept up to date in your pipeline.\n"
            + "  -h, --help      Show this help message and exit.\n"
            + "  -V, --version   Print version information and exit.\n"
            + "Commands:\n"
            + "  audit  API Foundry: examples and contracts kept up to date in your pipeline.\n",
            run.Output);
    }

    [Fact]
    public void A_description_longer_than_its_column_is_wrapped_under_it()
    {
        var run = CliRun.Of("audit", "--help");

        Assert.All(run.Output.Split('\n'), line => Assert.True(line.Length <= 80, line));
    }

    private static byte[] Golden(string name) => File.ReadAllBytes(Path.Combine(CliRun.Workspace, "golden", "cli", name));
}
