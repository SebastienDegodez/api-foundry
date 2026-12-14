namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The exit codes the command line decides besides the checks (DESIGN, pipeline-generation README): 64 for a command line it
/// does not accept, a source not supported among them (<c>git:</c>, until its connector), 1 for a run that cannot happen;
/// the person's language for the report; and the root command. The reasons are the ones picocli gives, as the golden outputs
/// pin them.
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
        { "option value is an option", ["audit", "--contract", "o.yaml", "--sarif", "--lang"], "Expected parameter for option '--sarif' but found '--lang'" },
        { "option value is a short option", ["audit", "--contract", "o.yaml", "--lang", "-h"], "Expected parameter for option '--language' but found '-h'" },
        { "option value is a flag", ["audit", "--contract", "o.yaml", "--sarif", "-h"], "Expected parameter for option '--sarif' but found '-h'" },
        { "option value is the separator", ["audit", "--contract", "--", "o.yaml"], "Expected parameter for option '--contract' but found '--'" },
        { "option value is the last separator", ["audit", "--contract", "o.yaml", "--sarif", "--"], "Expected parameter for option '--sarif' but found '--'" },
        { "contract value is an option", ["audit", "--contract", "--sarif", "x"], "Expected parameter for option '--contract' but found '--sarif'" },
        { "option value is its own alias", ["audit", "--contract", "x", "--lang", "--language"], "Expected parameter for option '--language' but found '--language'" },
        { "option value is the version flag", ["audit", "--contract", "x", "--lang", "-V"], "Expected parameter for option '--language' but found '-V'" },
        { "microcks url without value", ["audit", "--contract=x", "--microcks-url"], "Missing required parameter for option '--microcks-url' (<url>)" },
        { "colon is no separator", ["audit", "--contract:o.yaml"], "Missing required option: '--contract=<source>'" },
        { "colon is no separator with a contract", ["audit", "--contract:o.yaml", "--contract", "x"], "Unknown option: '--contract:o.yaml'" },
        { "directive is an argument", ["audit", "[diagram]", "--contract", "x"], "Unmatched argument at index 1: '[diagram]'" },
        { "help twice", ["audit", "-h", "-h"], "option '--help' should be specified only once" },
        { "help twice by its two names", ["audit", "--contract", "x", "--help", "-h"], "option '--help' should be specified only once" },
        { "version twice", ["audit", "--contract", "x", "-V", "-V"], "option '--version' should be specified only once" },
        { "help twice at the root", ["-h", "-h"], "option '--help' should be specified only once" },
        { "language twice", ["audit", "--contract", "x", "--lang=fr", "--lang=en"], "option '--language' (fr|en) should be specified only once" },
        { "unknown option and an argument", ["audit", "--contract", "x", "--colour", "extra"], "Unknown options: '--colour', 'extra'" },
        { "options after the separator", ["audit", "--contract", "x", "--", "--sarif", "x"], "Unknown options: '--sarif', 'x'" },
        { "equals value is a short flag", ["audit", "--contract", "x", "--sarif=-V"], "Expected parameter for option '--sarif' but found '-V'" },
        { "equals value is an option", ["audit", "--contract", "x", "--sarif=--lang"], "Expected parameter for option '--sarif' but found '--lang'" },
        { "language equals value is an option", ["audit", "--contract", "x", "--lang=--sarif"], "Expected parameter for option '--language' but found '--sarif'" },
        { "contract equals value is an option", ["audit", "--contract=--sarif"], "Expected parameter for option '--contract' but found '--sarif'" },
        { "contract equals value is a flag", ["audit", "--contract=-h"], "Expected parameter for option '--contract' but found '-h'" },
        { "address equals value is an option", ["audit", "--contract=x", "--microcks-url=--lang"], "Expected parameter for option '--microcks-url' but found '--lang'" },
        { "equals value is the separator", ["audit", "--contract=x", "--sarif=--"], "Expected parameter for option '--sarif' but found '--'" },
        { "option value is a cluster", ["audit", "--contract", "-hV"], "Expected parameter for option '--contract' but found '-hV'" },
        { "option value starts a cluster", ["audit", "--contract", "-hx"], "Expected parameter for option '--contract' but found '-hx'" },
        { "equals value is a cluster", ["audit", "--contract=x", "--sarif=-hV"], "Expected parameter for option '--sarif' but found '-hV'" },
        { "help twice in a cluster", ["audit", "-hVh"], "option '--help' should be specified only once" },
        { "help twice in a cluster of two", ["audit", "--contract", "x", "-hh"], "option '--help' should be specified only once" },
        { "help twice, cluster then flag", ["audit", "-hhV"], "option '--help' should be specified only once" },
        { "version twice, cluster then flag", ["audit", "--contract", "x", "-hV", "-V"], "option '--version' should be specified only once" },
        { "help twice, false then flag", ["audit", "--contract", "x", "--help=false", "-h"], "option '--help' should be specified only once" },
        { "help twice, flag then value", ["--help", "--help=true"], "option '--help' should be specified only once" },
        { "help is not a boolean", ["audit", "--help=x"], "Invalid value for option '--help': 'x' is not a boolean" },
        { "help by its short name is not a boolean", ["audit", "-h=x"], "Invalid value for option '--help': 'x' is not a boolean" },
        { "help yes is not a boolean", ["audit", "--help=yes"], "Invalid value for option '--help': 'yes' is not a boolean" },
        { "invalid before twice", ["audit", "--help=true", "--help=x"], "Invalid value for option '--help': 'x' is not a boolean" },
        { "version is not a boolean", ["audit", "--version=1"], "Invalid value for option '--version': '1' is not a boolean" },
        { "root version is not a boolean", ["--version=x"], "Invalid value for option '--version': 'x' is not a boolean" },
        { "root version short is not a boolean", ["-V=x", "audit"], "Invalid value for option '--version': 'x' is not a boolean" },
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
    public async Task A_contract_source_the_CLI_does_not_accept_ends_with_the_usage_code_and_its_reason_only(string usage, string[] arguments, string message)
    {
        var run = await CliRun.Of(arguments);

        Assert.True(run.ExitCode == 64, usage + ": " + run.Described);
        Assert.Contains(message, run.Errors, StringComparison.Ordinal);
        Assert.DoesNotContain("Usage:", run.Errors, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Output);
    }

    [Theory]
    [MemberData(nameof(UsageErrors))]
    public async Task A_command_line_the_CLI_does_not_accept_ends_with_the_usage_code(string usage, string[] arguments, string message)
    {
        var run = await CliRun.Of(arguments);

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
    public async Task An_invalid_address_is_a_usage_error_checked_first(string option, string address)
    {
        // Checked before the contract is read and before Microcks is called: no Microcks runs.
        var run = await CliRun.Of("audit", "--contract", "microcks:Order API:1.0", option, address);

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal(option + " needs an absolute http or https address, not: " + address + "\n", run.Errors);
    }

    [Theory]
    [InlineData("--contract=--x", "--x")]
    [InlineData("--contract=a=b", "a=b")]
    public async Task An_equals_value_that_is_no_option_is_taken_as_it_is(string argument, string path)
    {
        var run = await CliRun.Of("audit", argument);

        Assert.Equal((1, "file not readable or not writable: " + path + "\n"), (run.ExitCode, run.Errors));
    }

    [Theory]
    [InlineData("-hx")]
    [InlineData("-hxV")]
    [InlineData("-hz")]
    [InlineData("-hV")]
    [InlineData("--help=true")]
    [InlineData("--help=TRUE")]
    [InlineData("--help=false")]
    [InlineData("--help=")]
    [InlineData("-h=true")]
    public async Task A_cluster_or_a_flag_with_its_value_asks_for_the_help_and_what_follows_the_flags_is_ignored(string flags)
    {
        var run = await CliRun.Of("audit", flags);

        Assert.Equal(0, run.ExitCode);
        Assert.StartsWith("Usage: foundry audit [-hV] --contract=<source>", run.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("-Vx")]
    [InlineData("-V=true")]
    [InlineData("--version=")]
    public async Task A_cluster_that_asks_only_for_the_version_prints_nothing_for_audit(string flags)
    {
        var run = await CliRun.Of("audit", flags);

        Assert.Equal((0, string.Empty), (run.ExitCode, run.Output));
    }

    [Fact]
    public async Task A_cluster_of_the_root_asks_for_the_root_help()
    {
        var run = await CliRun.Of("-hx");

        Assert.Equal(0, run.ExitCode);
        Assert.StartsWith("Usage: foundry [-hV] [COMMAND]\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_cluster_that_does_not_start_with_a_flag_is_an_argument_nothing_takes()
    {
        var run = await CliRun.Of("audit", "-xh");

        Assert.Equal(64, run.ExitCode);
        Assert.StartsWith("Missing required option: '--contract=<source>'\n", run.Errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("foo", "Unmatched argument at index 0: 'foo'")]
    [InlineData("[diagram]", "Unmatched argument at index 0: '[diagram]'")]
    [InlineData("--colour", "Unknown option: '--colour'")]
    public async Task What_nothing_takes_before_the_command_is_told_with_the_usage_of_the_root(string before, string message)
    {
        var run = await CliRun.Of(before, "audit", "--contract", "x");

        Assert.Equal(64, run.ExitCode);
        Assert.StartsWith(message + "\nUsage: foundry [-hV] [COMMAND]\n", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_empty_value_after_an_equals_sign_is_the_empty_string()
    {
        var empty = await CliRun.Of("audit", "--contract=");
        var language = await CliRun.In(CliRun.French, "audit", "--contract=missing.yaml", "--lang=");
        var report = await CliRun.Of("audit", "--contract=missing.yaml", "--sarif=");
        var address = await CliRun.Of("audit", "--contract=microcks:A:1", "--microcks-url=");

        Assert.Equal((1, "file not readable or not writable: \n"), (empty.ExitCode, empty.Errors));
        // --lang= is the empty language, which is English whatever LANG says.
        Assert.Equal((1, "file not readable or not writable: missing.yaml\n"), (language.ExitCode, language.Errors));
        Assert.Equal((1, "file not readable or not writable: missing.yaml\n"), (report.ExitCode, report.Errors));
        Assert.Equal((64, "--microcks-url needs an absolute http or https address, not: \n"), (address.ExitCode, address.Errors));
    }

    [Fact]
    public async Task A_path_is_written_with_the_separator_of_the_system()
    {
        var sarif = Path.Combine(Directory.CreateTempSubdirectory("foundry-path-").FullName, "x.sarif");
        var doubled = sarif.Replace("/x.sarif", "//x.sarif", StringComparison.Ordinal);

        var run = await CliRun.Of("audit", "--contract", "reference/payment-api-2.1-audit//payment-api.yaml", "--sarif", doubled);

        Assert.Equal(0, run.ExitCode);
        Assert.EndsWith("Written: " + sarif + "\n", run.Output, StringComparison.Ordinal);
        Assert.Equal("file not readable or not writable: a/b.yaml\n", (await CliRun.Of("audit", "--contract", "a//b.yaml")).Errors);
        Assert.Equal("file not readable or not writable: a/b\n", (await CliRun.Of("audit", "--contract", "a/b/")).Errors);
        Directory.Delete(Path.GetDirectoryName(sarif)!, recursive: true);
    }

    [Fact]
    public async Task A_secret_file_that_is_a_folder_or_cannot_be_opened_is_a_file_error()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-secret-").FullName;
        try
        {
            var run = await CliRun.Of("audit", "--contract", "microcks:A:1", "--microcks-url", "http://localhost:1", "--microcks-client-secret-file", folder + "//");

            Assert.Equal(1, run.ExitCode);
            Assert.Equal("file not readable or not writable: Cannot read the Microcks client secret file " + folder + "\n", run.Errors);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public async Task The_message_of_an_unexpected_argument_exception_has_no_parameter_suffix()
    {
        var run = await CliRun.Of("audit", "--contract", "microcks:A:1", "--microcks-url", "http://localhost:1", "--microcks-token-url", "http://keycloak/token", "--microcks-client-secret-file", Path.Combine(CliRun.Workspace, "reference/order-api-1.3-audit/order-api.yaml"));

        Assert.StartsWith("generation impossible: System.ArgumentException: The Microcks token endpoint must use https to receive the client secret: http://keycloak/token\n", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_help_language_is_the_one_of_LC_ALL_before_LANG_and_an_empty_variable_is_unset()
    {
        var all = await CliRun.In(new Dictionary<string, string> { ["LC_ALL"] = "fr_FR.UTF-8", ["LANG"] = "en_US.UTF-8" }, "--help");
        var posix = await CliRun.In(new Dictionary<string, string> { ["LC_ALL"] = "C", ["LANG"] = "fr_FR.UTF-8" }, "--help");
        var empty = await CliRun.In(new Dictionary<string, string> { ["LC_ALL"] = string.Empty, ["LANG"] = "fr_FR.UTF-8" }, "--help");

        Assert.Contains("exemples et contrats à jour", all.Output, StringComparison.Ordinal);
        Assert.Contains("examples and contracts kept up to date", posix.Output, StringComparison.Ordinal);
        Assert.Contains("exemples et contrats à jour", empty.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_address_of_the_environment_is_checked_as_the_option_is()
    {
        var run = await CliRun.In(new Dictionary<string, string> { ["FOUNDRY_MICROCKS_URL"] = "ftp://microcks" }, "audit", "--contract", "microcks:Order API:1.0");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.Equal("--microcks-url needs an absolute http or https address, not: ftp://microcks\n", run.Errors);
    }

    [Fact]
    public async Task The_token_address_is_checked_before_the_Microcks_address()
    {
        var run = await CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "ftp://a", "--microcks-token-url", "ftp://b");

        Assert.True(run.ExitCode == 64, run.Described);
        Assert.StartsWith("--microcks-token-url", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_address_of_Microcks_is_checked_before_the_source_is_read()
    {
        var run = await CliRun.Of("audit", "--contract", "git:a", "--microcks-url", "ftp://a");

        Assert.Equal("--microcks-url needs an absolute http or https address, not: ftp://a\n", run.Errors);
    }

    [Fact]
    public async Task A_refusal_is_in_French_with_LANG_fr_and_with_the_language_option()
    {
        var byLang = await CliRun.In(CliRun.French, "audit", "--contract", "git:a");
        var byOption = await CliRun.Of("audit", "--contract", "git:a", "--lang", "fr");

        Assert.Equal(64, byLang.ExitCode);
        Assert.Contains("source de contrat non prise en charge : git:", byLang.Errors, StringComparison.Ordinal);
        Assert.Contains("source de contrat non prise en charge : git:", byOption.Errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("missing contract file", "missing.yaml", "file not readable or not writable: missing.yaml")]
    [InlineData("Microcks not configured", "microcks:Order API:1.0", "Microcks unavailable")]
    [InlineData("a one-letter drive is a path", "a:x", "file not readable or not writable: a:x")]
    [InlineData("an option-like value is a path", "-x", "file not readable or not writable: -x")]
    public async Task A_run_that_cannot_happen_ends_with_code_one(string why, string contract, string message)
    {
        var run = await CliRun.Of("audit", "--contract=" + contract);

        Assert.True(run.ExitCode == 1, why + ": " + run.Described);
        Assert.Equal(message + "\n", run.Errors);
        Assert.Equal(string.Empty, run.Output);
    }

    [Fact]
    public async Task A_Microcks_that_does_not_answer_ends_with_code_one()
    {
        var run = await CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1");

        Assert.Equal(1, run.ExitCode);
        Assert.Equal("Microcks unavailable\n", run.Errors);
    }

    [Fact]
    public async Task A_secret_file_that_cannot_be_read_is_a_file_error_and_a_secret_over_http_is_refused()
    {
        var unreadable = await CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1", "--microcks-client-secret-file", "no-such-secret");
        var insecure = await CliRun.Of("audit", "--contract", "microcks:Order API:1.0", "--microcks-url", "http://localhost:1", "--microcks-token-url", "http://keycloak/token", "--microcks-client-secret-file", Path.Combine(CliRun.Workspace, "reference/order-api-1.3-audit/order-api.yaml"));

        Assert.Equal(1, unreadable.ExitCode);
        Assert.Equal("file not readable or not writable: Cannot read the Microcks client secret file no-such-secret\n", unreadable.Errors);
        Assert.Equal(1, insecure.ExitCode);
        Assert.StartsWith("generation impossible: System.ArgumentException: The Microcks token endpoint must use https", insecure.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Help_ends_with_zero_and_names_the_options()
    {
        var run = await CliRun.Of("audit", "--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.Contains("--contract", run.Output, StringComparison.Ordinal);
        Assert.Equal(string.Empty, run.Errors);
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("-hV")]
    [InlineData("-Vh")]
    public async Task Help_wins_over_the_version_and_over_what_is_missing(string flags)
    {
        var run = await CliRun.Of("audit", flags);

        Assert.Equal(0, run.ExitCode);
        Assert.StartsWith("Usage: foundry audit [-hV] --contract=<source>", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_help_of_an_option_without_its_value_is_the_error_not_the_help()
    {
        var run = await CliRun.Of("audit", "-h", "--contract");

        Assert.Equal(64, run.ExitCode);
        Assert.StartsWith("Missing required parameter for option '--contract' (<source>)\n", run.Errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_root_help_lists_the_commands_there_are()
    {
        var run = await CliRun.Of("--help");

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.Contains("  audit  ", run.Output, StringComparison.Ordinal);
        Assert.StartsWith("Usage: foundry [-hV] [COMMAND]\nAPI Foundry: examples and contracts kept up to date in your pipeline.\n", run.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--version")]
    [InlineData("-V")]
    public async Task The_version_of_the_root_command_is_the_build_s(string flag)
    {
        var run = await CliRun.Of(flag);

        Assert.True(run.ExitCode == 0, run.Errors);
        Assert.False(string.IsNullOrWhiteSpace(run.Output));
        Assert.EndsWith("\n", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_version_flag_before_the_command_is_the_root_s_and_the_audit_command_has_no_version_text()
    {
        var root = await CliRun.Of("--version", "audit");
        var audit = await CliRun.Of("audit", "--version");

        Assert.Equal((await CliRun.Of("--version")).Output, root.Output);
        Assert.Equal(0, audit.ExitCode);
        Assert.Equal(string.Empty, audit.Output);
    }

    [Fact]
    public async Task The_language_of_the_usage_help_is_the_one_of_LANG()
    {
        var french = await CliRun.In(CliRun.French, "--help");
        var other = await CliRun.In(new Dictionary<string, string> { ["LANG"] = "de_DE.UTF-8" }, "--help");
        var none = await CliRun.In(new Dictionary<string, string>(), "--help");

        Assert.Contains("exemples et contrats à jour", french.Output, StringComparison.Ordinal);
        Assert.Contains("examples and contracts kept up to date", other.Output, StringComparison.Ordinal);
        Assert.Equal(other.Output, none.Output);
    }
}
