using System.CommandLine;
using System.CommandLine.Parsing;
using System.Reflection;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// Entry point and composition root of the command line (<c>foundry</c>): reads the command line with System.CommandLine,
/// wires the use cases of the application to the adapters of the infrastructure with constructors, and answers an exit
/// code. A command line it does not understand ends with exit code 64, laid out as the Java command line (picocli) lays
/// it out: the reason, then the usage of the command on the error output (E1.6).
/// </summary>
internal static class FoundryCli
{
    private static readonly string[] Commands = ["audit"];

    /// <summary>Runs one command and answers its exit code.</summary>
    public static int Run(string[] arguments, TextWriter output, TextWriter errors, IReadOnlyDictionary<string, string> variables, string workingDirectory) =>
        Run(arguments, output, errors, variables, workingDirectory, Version());

    public static int Run(string[] arguments, TextWriter output, TextWriter errors, IReadOnlyDictionary<string, string> variables, string workingDirectory, string version)
    {
        var environment = new CliEnvironment(variables);
        var model = new CommandModel();
        var tokens = Expanded(arguments);
        var result = model.Root.Parse(tokens, new ParserConfiguration { ResponseFileTokenReplacer = null });
        var audit = result.CommandResult.Command == model.Audit;
        // A flag written before the command (foundry --version audit) is the root's: the request is answered at once.
        var rootHelp = result.GetResult(model.RootHelp) is not null && result.GetValue(model.RootHelp);
        var rootVersion = result.GetResult(model.RootVersion) is not null && result.GetValue(model.RootVersion);
        var auditHelp = audit && result.GetValue(model.AuditHelp);
        var auditVersion = audit && result.GetValue(model.AuditVersion);
        var refusal = Refusal(model, result, tokens, audit, rootHelp || rootVersion || auditHelp || auditVersion);
        if (refusal is not null)
        {
            errors.Write(refusal + "\n" + UsageHelp.Of(Help(audit, environment)));
            return ExitCode.Usage;
        }
        if (rootHelp || auditHelp)
        {
            output.Write(UsageHelp.Of(Help(audit && !rootHelp, environment)));
            return ExitCode.Valid;
        }
        if (rootVersion || auditVersion)
        {
            // The Java audit command has no version text to print; the root one is the build's.
            output.Write(rootVersion ? version + "\n" : string.Empty);
            return ExitCode.Valid;
        }
        if (!audit)
        {
            errors.Write("Missing command: " + string.Join(", ", Commands) + "\n" + UsageHelp.Of(Help(false, environment)));
            return ExitCode.Usage;
        }
        return Audit(model, result, output, errors, environment, workingDirectory);
    }

    private static int Audit(CommandModel model, ParseResult result, TextWriter output, TextWriter errors, CliEnvironment environment, string workingDirectory)
    {
        var command = new AuditCommand(output, environment, workingDirectory);
        var language = result.GetValue(model.Language);
        try
        {
            return command.Run(
                result.GetValue(model.Contract)!,
                result.GetValue(model.Sarif),
                language,
                new MicrocksOptions(result.GetValue(model.MicrocksUrl), result.GetValue(model.MicrocksClientId), result.GetValue(model.MicrocksClientSecretFile), result.GetValue(model.MicrocksTokenUrl)));
        }
#pragma warning disable CA1031 // Whatever stopped the run is told in the person's language, with its exit code.
        catch (Exception refusal)
#pragma warning restore CA1031
        {
            return new Refusals(command.Messages(language), errors).ExitCodeOf(refusal);
        }
    }

    /// <summary>
    /// The reason a command line is refused, in the order picocli finds it: an option without its value or given twice, then
    /// (unless the help or the version is asked) a missing required option and an argument nothing takes.
    /// </summary>
    private static string? Refusal(CommandModel model, ParseResult result, string[] tokens, bool audit, bool asked)
    {
        if (audit && OptionRefusal(model, result) is { } broken)
        {
            return broken;
        }
        if (asked)
        {
            return null;
        }
        if (audit && result.GetResult(model.Contract) is null)
        {
            return "Missing required option: '--contract=<source>'";
        }
        var unmatched = result.UnmatchedTokens.ToList();
        return unmatched.Count == 0 ? null : unmatched[0] is ['-', _, ..] && !AfterSeparator(tokens, unmatched[0])
            ? "Unknown option: '" + unmatched[0] + "'"
            : Unmatched(tokens, unmatched);
    }

    private static string? OptionRefusal(CommandModel model, ParseResult result)
    {
        foreach (var (option, parameter) in model.Valued)
        {
            var given = result.GetResult(option);
            if (given is null)
            {
                continue;
            }
            var label = "'" + option.Name + "' (" + parameter + ")";
            if (given.Tokens.Count == 0)
            {
                return "Missing required parameter for option " + label;
            }
            if (result.Tokens.Count(token => token.Value == option.Name || option.Aliases.Contains(token.Value)) > 1)
            {
                return "option " + label + " should be specified only once";
            }
        }
        return null;
    }

    private static string Unmatched(string[] tokens, List<string> unmatched)
    {
        var indexes = new List<int>();
        var from = 0;
        foreach (var token in unmatched)
        {
            var index = Array.IndexOf(tokens, token, from);
            indexes.Add(index);
            from = index + 1;
        }
        return unmatched.Count == 1
            ? "Unmatched argument at index " + indexes[0] + ": '" + unmatched[0] + "'"
            : "Unmatched arguments from index " + indexes[0] + ": " + string.Join(", ", unmatched.Select(token => "'" + token + "'"));
    }

    private static bool AfterSeparator(string[] tokens, string token)
    {
        var separator = Array.IndexOf(tokens, "--");
        return separator >= 0 && Array.IndexOf(tokens, token) > separator;
    }

    /// <summary>A cluster of short flags (<c>-hV</c>) is its flags.</summary>
    private static string[] Expanded(string[] arguments)
    {
        var separator = Array.IndexOf(arguments, "--");
        return [.. arguments.SelectMany((argument, index) =>
            (separator < 0 || index < separator) && argument is ['-', 'h' or 'V', 'h' or 'V'] ? new[] { "-" + argument[1], "-" + argument[2] } : [argument])];
    }

    /// <summary>The usage help, in the language of <c>LANG</c>, as the Java command line reads its message files for the system's.</summary>
    private static CommandHelp Help(bool audit, CliEnvironment environment)
    {
        var messages = MessageBundle.ForCommandLine(environment.Language(null));
        var description = messages.Raw("usage.description");
        OptionHelp[] flags =
        [
            new(["-h", "--help"], null, "Show this help message and exit."),
            new(["-V", "--version"], null, "Print version information and exit."),
        ];
        return audit
            ? new CommandHelp("foundry audit", description, [
                new OptionHelp(["--contract"], "<source>", messages.Raw("option.contract"), Required: true),
                .. flags,
                new OptionHelp(["--lang", "--language"], "fr|en", messages.Raw("option.language")),
                new OptionHelp(["--microcks-client-id"], "<id>", messages.Raw("option.microcks-client-id")),
                new OptionHelp(["--microcks-client-secret-file"], "<file>", messages.Raw("option.microcks-client-secret-file")),
                new OptionHelp(["--microcks-token-url"], "<url>", messages.Raw("option.microcks-token-url")),
                new OptionHelp(["--microcks-url"], "<url>", messages.Raw("option.microcks-url")),
                new OptionHelp(["--sarif"], "<file>", messages.Raw("option.sarif")),
            ], [])
            : new CommandHelp("foundry", description, flags, [("audit", description)]);
    }

    private static string Version() =>
        typeof(FoundryCli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
