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

    [Theory]
    [InlineData("FOUNDRY_TOKEN", "a\r\nX-Evil: 1")]
    [InlineData("FOUNDRY_TEAM_SPACE", "t\r\nX-Evil: 2")]
    public void A_header_value_with_a_control_character_is_refused_without_showing_it(string variable, string value)
    {
        var run = CliRun.In(new Dictionary<string, string> { [variable] = value, ["FOUNDRY_URL"] = Nowhere }, "review", "list", "--proposal", "p-1");

        Assert.True(run.ExitCode == 1, run.Errors);
        Assert.DoesNotContain("X-Evil", run.Output + run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", run.Output + run.Errors, StringComparison.Ordinal);
        Assert.Contains("control character", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void An_item_number_is_read_with_any_unicode_decimal_digit_as_Java_reads_it()
    {
        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = Nowhere }, "review", "accept", "--proposal", "p-1", "--item", "\uFF12");

        Assert.True(run.ExitCode == 1, run.Errors);
    }

    [Fact]
    public void A_check_the_messages_do_not_know_is_a_generation_impossible_refusal()
    {
        using var server = new OneAnswer("{\"files\":[],\"changes\":[],\"checks\":[{\"check\":\"unknown\",\"outcome\":\"PASSED\"}]}");
        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = server.Address }, "review", "preview", "--proposal", "p-1");

        Assert.True(run.ExitCode == 1, run.Errors);
        Assert.Contains("java.util.MissingResourceException: Can't find resource for bundle java.util.PropertyResourceBundle, key check.unknown", run.Errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("12", 12)]
    [InlineData("-3", -3)]
    [InlineData("\uFF12\uFF13", 23)]
    [InlineData("\u0663", 3)]
    [InlineData("+5", 5)]
    public void An_int_is_read_with_any_decimal_digit_as_Java_reads_it(string text, int expected) =>
        Assert.Equal(expected, Foundry.Cli.ArgumentScan.ParseInt(text));

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("1a")]
    [InlineData("\u00B2")]
    [InlineData("99999999999")]
    public void A_text_that_is_not_an_int_is_refused(string text) => Assert.Null(Foundry.Cli.ArgumentScan.ParseInt(text));

    [Fact]
    public void An_outcome_the_messages_do_not_know_stops_the_workflow_checks_as_Java_does()
    {
        var directory = Directory.CreateTempSubdirectory("foundry-workflows-").FullName;
        File.WriteAllText(Path.Combine(directory, "openapi.yaml"), "openapi: 3.0.0");
        using var server = new OneAnswer("{\"workflows\":{\"workflows\":[]},\"deliveries\":[{\"file\":\"w.yaml\",\"checks\":{\"checks\":[{\"check\":\"brand-new\",\"outcome\":\"SKIPPED\"}],\"deliverable\":false}}]}");

        var run = CliRun.In(directory, new Dictionary<string, string> { ["FOUNDRY_URL"] = server.Address }, "workflows", "--contract", "openapi.yaml", "--from-traffic");

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("Checks before delivery · w.yaml\n", run.Output);
        Assert.Equal("generation impossible: java.util.MissingResourceException: Can't find resource for bundle java.util.PropertyResourceBundle, key outcome.skipped\n", run.Errors);
        Directory.Delete(directory, true);
    }

    [Fact]
    public void An_outcome_the_messages_do_not_know_stops_the_correction_checks_as_Java_does()
    {
        using var server = new OneAnswer("{\"checks\":{\"checks\":[{\"check\":\"brand-new\",\"outcome\":\"SKIPPED\"}],\"deliverable\":false},\"deliverable\":false}");

        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_URL"] = server.Address }, "correction", "--contract", "git:a");

        Assert.Equal(1, run.ExitCode);
        Assert.EndsWith("Checks before delivery\n", run.Output, StringComparison.Ordinal);
        Assert.Contains("key outcome.skipped", run.Errors, StringComparison.Ordinal);
    }

    private sealed class OneAnswer : IDisposable
    {
        private readonly System.Net.HttpListener listener = new();

        public OneAnswer(string body)
        {
            using var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            probe.Start();
            var port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            Address = "http://127.0.0.1:" + port + "/";
            listener.Prefixes.Add(Address);
            listener.Start();
            _ = Task.Run(() =>
            {
                while (listener.IsListening)
                {
                    try
                    {
                        var context = listener.GetContext();
                        var bytes = System.Text.Encoding.UTF8.GetBytes(body);
                        context.Response.ContentType = "application/json";
                        context.Response.OutputStream.Write(bytes);
                        context.Response.Close();
                    }
                    catch (Exception ex) when (ex is System.Net.HttpListenerException or ObjectDisposedException or InvalidOperationException)
                    {
                        return;
                    }
                }
            });
        }

        public string Address { get; }

        public void Dispose() => listener.Close();
    }
}
