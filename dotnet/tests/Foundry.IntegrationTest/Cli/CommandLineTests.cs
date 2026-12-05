namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The exit codes the command line decides besides the checks (DESIGN, pipeline-generation README): 64 for a command line
/// it does not accept, a source not supported among them (<c>git:</c>, until its connector), 1 for a run that cannot happen;
/// the person's language for the report; and the root command. Ports the audit and root cases of CommandLineTest.java
/// and ScreenCommandLineTest.java; the reasons are the ones the Java command line (picocli) gives.
/// </summary>
public sealed class CommandLineTests
{
    private const string Order = "reference/order-api-1.3-audit/order-api.yaml";

    public static TheoryData<string, string[], string> UsageErrors => new()
    {
        { "no command", [], "Missing command" },
        { "unknown option", ["audit", "--contract", Order, "--colour"], "Unknown option: '--colour'" },
        { "unknown option at the root", ["--colour"], "Unknown option: '--colour'" },
        { "unknown command", ["foo"], "Unmatched argument at index 0: 'foo'" },
        { "command in capitals", ["AUDIT"], "Unmatched argument at index 0: 'AUDIT'" },
        { "no contract", ["audit"], "Missing required option: '--contract=<source>'" },
        { "no contract but an argument", ["audit", "extra"], "Missing required option: '--contract=<source>'" },
        { "contract without value", ["audit", "--contract"], "Missing required parameter for option '--contract' (<source>)" },
        { "report without value", ["audit", "--contract=x.yaml", "--sarif"], "Missing required parameter for option '--sarif' (<file>)" },
        { "contract twice", ["audit", "--contract", "a", "--contract", "b"], "option '--contract' (<source>) should be specified only once" },
        { "one argument nothing takes", ["audit", "--contract", Order, "extra"], "Unmatched argument at index 3: 'extra'" },
        { "arguments nothing takes", ["audit", "--contract", Order, "a", "b"], "Unmatched arguments from index 3: 'a', 'b'" },
        { "argument after the separator", ["audit", "--contract", Order, "--", "extra"], "Unmatched argument at index 4: 'extra'" },
    };

    public static TheoryData<string, string[], string> SourceErrors => new()
    {
        { "git source", ["audit", "--contract", "git:payments/order-api/openapi.yaml"], "contract source not supported: git:" },
        { "other scheme", ["audit", "--contract", "ab:x"], "contract source not supported: ab:" },
        { "Microcks API without version", ["audit", "--contract", "microcks:Order API"], "microcks:<API name>:<version>" },
        { "Microcks API with an empty version", ["audit", "--contract", "microcks:Order API:"], "not microcks:Order API:" },
        { "Microcks API without name", ["audit", "--contract", "microcks::1"], "not microcks::1" },
    };

    [Theory]
    [MemberData(nameof(SourceErrors))]
    public void A_contract_source_the_CLI_does_not_accept_ends_with_the_usage_code_and_its_reason_only(string usage, string[] arguments, string message)
    {
        var run = CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("Usage:", run.Errors, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Output);
    }

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public void A_command_line_the_CLI_does_not_accept_ends_with_the_usage_code(string usage, string[] arguments, string message)
    {
        var run = CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.Contains("Usage: foundry", run.Errors, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Output);
    }

    [Theory]
    [InlineData("--microcks-url", "ftp://microcks:8080")]
    [InlineData("--microcks-url", "http://")]
    [InlineData("--microcks-url", "not a url")]
    [InlineData("--microcks-url", "HTTP://microcks")]
    [InlineData("--microcks-token-url", "ftp://keycloak/token")]
    public void An_invalid_address_is_a_usage_error_checked_first(string option, string address)
    {
        // Checked before the contract is read and before Microcks is called: no Microcks runs.
        var run = CliRun.Of("audit", "--contract", "microcks:Order API:1.0", option, address);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal(option + " needs an absolute http or https address, not: " + address + "\n", run.Errors);
    }

    [Fact]
    public void The_address_of_the_environment_is_checked_as_the_option_is()
    {
        var run = CliRun.In(new Dictionary<string, string> { ["FOUNDRY_MICROCKS_URL"] = "ftp://microcks" }, "audit", "--contract", "microcks:Order API:1.0");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal("--microcks-url needs an absolute http or https address, not: ftp://microcks\n", run.Errors);
    }

    [Fact]
    public void The_token_address_is_checked_before_the_Microcks_address()
    {
        var run = CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "ftp://a", "--microcks-token-url", "ftp://b");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.StartsWith("--microcks-token-url", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void The_address_of_Microcks_is_checked_before_the_source_is_read()
    {
        var run = CliRun.Of("audit", "--contract", "git:a", "--microcks-url", "ftp://a");

        Assert.Equal("--microcks-url needs an absolute http or https address, not: ftp://a\n", run.Errors);
    }

    [Fact]
    public void A_refusal_is_in_French_with_LANG_fr_and_with_the_language_option()
    {
        var byLang = CliRun.In(CliRun.French, "audit", "--contract", "git:a");
        var byOption = CliRun.Of("audit", "--contract", "git:a", "--lang", "fr");

        Assert.Equal(64, byLang.ExitCode);
        Assert.Contains("source de contrat non prise en charge : git:", byLang.Errors, StringComparison.Ordinal);
        Assert.Contains("source de contrat non prise en charge : git:", byOption.Errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("missing contract file", "missing.yaml", "file not readable or not writable: missing.yaml")]
    [InlineData("Microcks not configured", "microcks:Order API:1.0", "Microcks unavailable")]
    [InlineData("a one-letter drive is a path", "a:x", "file not readable or not writable: a:x")]
    [InlineData("an option-like value is a path", "-x", "file not readable or not writable: -x")]
    public void A_run_that_cannot_happen_ends_with_code_one(string why, string contract, string message)
    {
        var run = CliRun.Of("audit", "--contract=" + contract);

        Assert.True(run.ExitCode == 1, why + ": " + run.Described);
        Assert.Equal(message + "\n", run.Errors);
        Assert.Equal(string.Empty, run.Output);
    }

    [Fact]
    public void A_Microcks_that_does_not_answer_ends_with_code_one()
    {
        var run = CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1");

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("Microcks unavailable\n", run.Errors);
    }

    [Fact]
    public void A_secret_file_that_cannot_be_read_is_a_file_error_and_a_secret_over_http_is_refused()
    {
        var unreadable = CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1", "--microcks-client-secret-file", "no-such-secret");
        var insecure = CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1", "--microcks-token-url", "http://keycloak/token", "--microcks-client-secret-file", Path.Combine(CliRun.Workspace, "reference/order-api-1.3-audit/order-api.yaml"));

        Assert.Equal(1, unreadable.ExitCode);
        Assert.Equal("file not readable or not writable: Cannot read the Microcks client secret file no-such-secret\n", unreadable.Errors);
        Assert.Equal(1, insecure.ExitCode);
        Assert.StartsWith("generation impossible: System.ArgumentException: The Microcks token endpoint must use https", insecure.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void Help_ends_with_zero_and_names_the_options()
    {
        var run = CliRun.Of("audit", "--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.Contains("--contract", run.Output, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Errors);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("-hV")]
    [InlineData("-Vh")]
    public void Help_wins_over_the_version_and_over_what_is_missing(string flags)
    {
        var run = CliRun.Of("audit", flags);

        Assert.Equal(0, run.ExitCode);
        Assert.StartsWith("Usage: foundry audit [-hV] --contract=<source>", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void The_help_of_an_option_without_its_value_is_the_error_not_the_help()
    {
        var run = CliRun.Of("audit", "-h", "--contract");

        Assert.Equal(64, run.ExitCode);
        Assert.StartsWith("Missing required parameter for option '--contract' (<source>)\n", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public void The_root_help_lists_the_commands_there_are()
    {
        var run = CliRun.Of("--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.Contains("  audit  ", run.Output, StringComparison.Ordinal);
        Assert.StartsWith("Usage: foundry [-hV] [COMMAND]\nAPI Foundry: examples and contracts kept up to date in your pipeline.\n", run.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--version")]
    [InlineData("-V")]
    public void The_version_of_the_root_command_is_the_build_s(string flag)
    {
        var run = CliRun.Of(flag);

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.False(string.IsNullOrWhiteSpace(run.Output));
        Assert.EndsWith("\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void A_version_flag_before_the_command_is_the_root_s_and_the_audit_command_has_no_version_text()
    {
        var root = CliRun.Of("--version", "audit");
        var audit = CliRun.Of("audit", "--version");

        Assert.Equal(CliRun.Of("--version").Output, root.Output);
        Assert.Equal(0, audit.ExitCode);
        Assert.Equal(string.Empty, audit.Output);
    }

    [Fact]
    public void The_language_of_the_usage_help_is_the_one_of_LANG()
    {
        var french = CliRun.In(CliRun.French, "--help");
        var other = CliRun.In(new Dictionary<string, string> { ["LANG"] = "de_DE.UTF-8" }, "--help");
        var none = CliRun.In(new Dictionary<string, string>(), "--help");

        Assert.Contains("exemples et contrats à jour", french.Output, StringComparison.Ordinal);
        Assert.Contains("examples and contracts kept up to date", other.Output, StringComparison.Ordinal);
        Assert.Equal(other.Output, none.Output);
    }
}
