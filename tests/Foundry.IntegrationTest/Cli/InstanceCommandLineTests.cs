namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Decides for the commands that drive a Foundry instance: the usage code (64) for a command line the command line does not
/// accept, an address checked before anything is read or sent, and help that ends with 0. The rows that run <c>generate</c>
/// (git source, Microcks API, technique, team space folder, the impossible generations, the report language, the archive)
/// wait for the core they run.
/// </summary>
public sealed class InstanceCommandLineTests
{
    public static TheoryData<string, string[], string> UsageErrors => new()
    {
        { "no command", [], "Missing command" },
        { "unknown option", ["review", "list", "--proposal", "p-1", "--colour"], "--colour" },
        { "unknown option of another command", ["traffic", "--har", "x.har", "--open"], "Unknown option: '--open'" },
        { "no proposal", ["review", "list"], "--proposal" },
    };

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public async Task A_command_line_the_command_line_does_not_accept_ends_with_the_usage_code(string usage, string[] arguments, string message)
    {
        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Errors);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
    }

    public static TheoryData<string, string> InvalidAddresses => new()
    {
        { "not a url", "not a url" },
        { "without scheme", "foundry.example.com/review" },
        { "not http", "ftp://foundry:8080" },
        { "no host", "http://" },
        { "upper case scheme", "HTTP://foundry.example.com" },
        { "empty", "" },
    };

    // Checked before the proposal is read and before the instance is called: none runs.
    [Theory]
    [MemberData(nameof(InvalidAddresses))]
    public async Task An_invalid_address_is_a_usage_error_checked_first(string which, string address)
    {
        var run = await CliRun.Of("review", "list", "--proposal", "p-1", "--foundry-url", address);

        Assert.True(run.ExitCode == 64, which + ": " + run.Errors);
        Assert.Equal("--foundry-url needs an absolute http or https address, not: " + address + "\n", run.Errors);
    }

    [Theory]
    [InlineData("review")]
    [InlineData("review list")]
    [InlineData("traffic")]
    [InlineData("divergences")]
    [InlineData("workflows")]
    [InlineData("correction")]
    [InlineData("pr")]
    public async Task Help_ends_with_zero(string command)
    {
        var run = await CliRun.Of([.. command.Split(' '), "--help"]);

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.StartsWith("Usage: foundry " + command + " ", run.Output, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Errors);
    }

    [Fact]
    public async Task The_help_asked_of_the_root_wins_over_the_one_of_its_command_and_a_version_over_nothing()
    {
        var root = await CliRun.Of("--help", "review", "list", "--version");
        var version = await CliRun.Of("review", "--version", "list", "--help");

        Assert.StartsWith("Usage: foundry [-hV] [COMMAND]\n", root.Output, StringComparison.Ordinal);
        Assert.Equal((0, string.Empty, string.Empty), (version.ExitCode, version.Output, version.Errors));
    }

    [Fact]
    public async Task The_commands_of_review_are_listed_by_name_and_named_in_the_order_they_are_declared()
    {
        var help = await CliRun.Of("review", "--help");
        var missing = await CliRun.Of("review");

        Assert.Contains("Commands:\n  accept    Accept an item.\n  approve   Approve", help.Output, StringComparison.Ordinal);
        Assert.StartsWith("Missing command: list, accept, correct, reject, approve, download, describe or preview\n", missing.Errors, StringComparison.Ordinal);
    }

    public static TheoryData<string[], string> NumbersAreReadAsJavaReadsThem => new()
    {
        { ["review", "accept", "--proposal", "p", "--item", "0x10"], "Invalid value for option '--item': '0x10' is not an int" },
        { ["review", "accept", "--proposal", "p", "--item", " 5"], "Invalid value for option '--item': ' 5' is not an int" },
        { ["review", "accept", "--proposal", "p", "--item", "1.5"], "Invalid value for option '--item': '1.5' is not an int" },
        { ["review", "accept", "--proposal", "p", "--item", "99999999999"], "Invalid value for option '--item': '99999999999' is not an int" },
        { ["review", "accept", "--proposal", "p", "--item="], "Invalid value for option '--item': '' is not an int" },
    };

    [Theory]
    [MemberData(nameof(NumbersAreReadAsJavaReadsThem))]
    public async Task An_item_that_is_no_int_is_refused_with_the_usage_of_its_command(string[] arguments, string reason)
    {
        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, run.Errors);
        Assert.StartsWith(reason + "\nUsage: foundry review accept [-hV] [--foundry-url=<url>] --item=<number>\n", run.Errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("010")]
    [InlineData("+5")]
    public async Task An_item_written_with_a_sign_or_a_leading_zero_is_a_number(string item)
    {
        var run = await CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = "http://127.0.0.1:9" }, "review", "accept", "--proposal", "p", "--item", item);

        Assert.Equal("Foundry unreachable at http://127.0.0.1:9\n", run.Errors);
        Assert.Equal(1, run.ExitCode);
    }

    [Fact]
    public async Task A_flag_takes_true_or_false_and_is_refused_twice()
    {
        var off = await CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = "http://127.0.0.1:9" }, "correction", "--contract", "c", "--open=false");
        var bad = await CliRun.Of("correction", "--contract", "c", "--open=x");
        var twice = await CliRun.Of("correction", "--contract", "c", "--open", "--open");

        Assert.Equal("Foundry unreachable at http://127.0.0.1:9\n", off.Errors);
        Assert.StartsWith("Invalid value for option '--open': 'x' is not a boolean\nUsage: foundry correction [-hV] [--open] --contract=<key>", bad.Errors, StringComparison.Ordinal);
        Assert.StartsWith("option '--open' should be specified only once\nUsage: foundry correction", twice.Errors, StringComparison.Ordinal);
    }

    public static TheoryData<string[], string, string> RefusalsOfTheCommandThatRefuses => new()
    {
        { ["foo", "review"], "Unmatched argument at index 0: 'foo'", "Usage: foundry [-hV] [COMMAND]\n" },
        { ["foo", "audit", "--x"], "Missing required option: '--contract=<source>'", "Usage: foundry audit [-hV] --contract=<source>" },
        { ["review", "list", "foo", "--proposal", "p"], "Unmatched argument at index 2: 'foo'", "Usage: foundry review list [-hV]" },
        { ["review", "--proposal", "p", "list"], "Missing required option: '--proposal=<id>'", "Usage: foundry review list [-hV]" },
        { ["review", "correct", "--proposal", "p"], "Missing required options: '--item=<number>', '--path=<path>', '--value=<json>'", "Usage: foundry review correct [-hV]" },
        { ["pr"], "Missing required options: '--proposal=<id>', '--repository=<name>'", "Usage: foundry pr [-hV]" },
        { ["workflows", "--contract", "c", "--open"], "Unknown option: '--open'", "Usage: foundry workflows [-hV] [--from-traffic]" },
        { ["review", "list", "--help", "--proposal"], "Missing required parameter for option '--proposal' (<id>)", "Usage: foundry review list [-hV]" },
    };

    [Theory]
    [MemberData(nameof(RefusalsOfTheCommandThatRefuses))]
    public async Task The_refusal_comes_with_the_usage_of_the_command_that_refuses(string[] arguments, string reason, string usage)
    {
        var run = await CliRun.Of(arguments);

        Assert.Equal(64, run.ExitCode);
        Assert.StartsWith(reason + "\n" + usage, run.Errors, StringComparison.Ordinal);
    }
}
