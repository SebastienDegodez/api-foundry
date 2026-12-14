namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The command lines of the actions of the screens beyond the review (E5.4): traffic and HAR, divergences, Arazzo
/// workflows, the correction of an audit and the pull request. A command line they do not accept ends with 64 before
/// anything is sent, a Foundry instance that does not answer with 1, in the person's language. Their results against an
/// instance are proven by <see cref="InstanceGoldenTests"/>.
/// </summary>
public sealed class ScreenCommandLineTests
{
    private const string Nowhere = "http://127.0.0.1:9/";

    /// <summary>The root help lists the commands there are: not <c>generate</c>, which waits for the core it runs.</summary>
    [Fact]
    public async Task Every_action_of_the_screens_is_a_command()
    {
        var run = await CliRun.Of("--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        foreach (var command in new[] { "review", "audit", "traffic", "divergences", "workflows", "correction", "pr" })
        {
            Assert.Contains("  " + command + " ", run.Output, StringComparison.Ordinal);
        }
    }

    public static TheoryData<string, string[], string> UsageErrors => new()
    {
        { "no HAR", ["traffic"], "--har" },
        { "API without version", ["divergences", "--api", "Claims API", "--foundry-url", Nowhere], "--api is written <name>:<version>, not: Claims API" },
        { "API with an empty version", ["divergences", "--api", "Claims API:", "--foundry-url", Nowhere], "--api is written" },
        { "workflows without contract", ["workflows", "--from-traffic"], "--contract" },
        { "workflows of nothing", ["workflows", "--contract", "openapi.yaml", "--foundry-url", Nowhere], "choose one: --from-traffic or --arazzo <file>" },
        { "workflows of both", ["workflows", "--contract", "openapi.yaml", "--from-traffic", "--arazzo", "a.yaml", "--foundry-url", Nowhere], "choose one: --from-traffic or --arazzo <file>" },
        { "correction without contract", ["correction"], "--contract" },
        { "pull request without repository", ["pr", "--proposal", "p-1"], "--repository" },
        { "no Foundry address", ["divergences"], "the address of Foundry is missing: --foundry-url or FOUNDRY_URL" },
    };

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public async Task A_command_line_the_screens_do_not_accept_ends_with_the_usage_code(string usage, string[] arguments, string message)
    {
        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Errors);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_refusal_is_in_French_with_lang_fr()
    {
        var run = await CliRun.Of("workflows", "--contract", "openapi.yaml", "--lang", "fr", "--foundry-url", Nowhere);

        Assert.True(run.ExitCode == 64, run.Errors);
        Assert.Contains("choisissez l'un : --from-traffic ou --arazzo <fichier>", run.Errors, StringComparison.Ordinal);
    }

    public static TheoryData<string[]> Commands => new()
    {
        { ["divergences"] },
        { ["correction", "--contract", "git:openapi.yaml"] },
        { ["pr", "--proposal", "p-1", "--repository", "payments/order-api"] },
    };

    [Theory]
    [MemberData(nameof(Commands))]
    public async Task A_Foundry_instance_that_does_not_answer_ends_with_one_in_the_persons_language(string[] arguments)
    {
        var run = await CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = Nowhere, ["LANG"] = "fr_FR.UTF-8" }, arguments);

        Assert.True(run.ExitCode == 1, run.Errors);
        Assert.Contains("Foundry injoignable à http://127.0.0.1:9", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_HAR_file_that_cannot_be_read_ends_with_one()
    {
        var run = await CliRun.Of("traffic", "--har", "absent-capture.har", "--foundry-url", Nowhere);

        Assert.True(run.ExitCode == 1, run.Errors);
        Assert.Contains("absent-capture.har", run.Errors, StringComparison.Ordinal);
    }
}
