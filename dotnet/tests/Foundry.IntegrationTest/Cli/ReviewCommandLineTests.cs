namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Ports ReviewCommandLineTest.java: the command line of <c>foundry review</c> (E5.4): every action of the Review screen and
/// of the preview is a command; a command line it does not accept ends with 64 before anything is sent, a Foundry instance
/// that does not answer with 1. Its decisions against an instance are proven by <see cref="InstanceGoldenTests"/>.
/// </summary>
public sealed class ReviewCommandLineTests
{
    private const string Nowhere = "http://127.0.0.1:9/";

    [Fact]
    public void Every_action_of_the_Review_screen_is_a_command()
    {
        var run = CliRun.Of("review", "--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        foreach (var command in new[] { "list", "accept", "correct", "reject", "approve", "download", "describe", "preview" })
        {
            Assert.Contains("  " + command + " ", run.Output, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_refusal_is_in_the_persons_language()
    {
        var run = CliRun.In(CliRun.French, "review", "list", "--proposal", "p-1");

        Assert.True(run.ExitCode == 64, run.Errors);
        Assert.Contains("l'adresse de Foundry manque", run.Errors, StringComparison.Ordinal);
    }

    public static TheoryData<string, string[], string> UsageErrors => new()
    {
        { "no command", ["review"], "Missing command" },
        { "no proposal", ["review", "accept", "--item", "1"], "--proposal" },
        { "no item", ["review", "accept", "--proposal", "p-1"], "--item" },
        { "no reason", ["review", "reject", "--proposal", "p-1", "--item", "1"], "--reason" },
        { "blank reason", ["review", "reject", "--proposal", "p-1", "--item", "1", "--reason", " ", "--foundry-url", Nowhere], "a rejection needs a reason" },
        { "no value", ["review", "correct", "--proposal", "p-1", "--item", "1", "--path", "request.body.price"], "--value" },
        { "no Foundry address", ["review", "list", "--proposal", "p-1"], "the address of Foundry is missing: --foundry-url or FOUNDRY_URL" },
        { "Foundry address not http", ["review", "list", "--proposal", "p-1", "--foundry-url", "foundry.example.com"], "--foundry-url needs an absolute http or https address" },
    };

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public void A_command_line_the_review_does_not_accept_ends_with_the_usage_code(string usage, string[] arguments, string message)
    {
        var run = CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Errors);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void The_token_never_travels_over_plain_http_outside_the_loopback()
    {
        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_TOKEN"] = "secret-token", ["FOUNDRY_URL"] = "http://foundry.example.com/" }, "review", "list", "--proposal", "p-1");

        Assert.True(run.ExitCode == 64, run.Errors);
        Assert.Contains("--foundry-url needs https to send your token", run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-token", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void A_Foundry_instance_that_does_not_answer_ends_with_one()
    {
        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = Nowhere }, "review", "accept", "--proposal", "p-1", "--item", "1");

        Assert.True(run.ExitCode == 1, run.Errors);
        Assert.Contains("Foundry unreachable at http://127.0.0.1:9", run.Errors, StringComparison.Ordinal);
    }
}
