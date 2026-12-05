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
        // System.CommandLine routes the command; the options are read as picocli reads them (ArgumentScan).
        var routed = model.Root.Parse(tokens, new ParserConfiguration { ResponseFileTokenReplacer = null });
        var scan = ArgumentScan.Of(model, tokens);
        var audit = scan.Audit && routed.CommandResult.Command == model.Audit;
        var rootHelp = scan.RootHelp;
        var rootVersion = scan.RootVersion;
        var auditHelp = scan.AuditHelp;
        var auditVersion = scan.AuditVersion;
        var refusal = scan.Refusal ?? scan.Incomplete();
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
        return Audit(model, scan, output, errors, environment, workingDirectory);
    }

    private static int Audit(CommandModel model, ArgumentScan scan, TextWriter output, TextWriter errors, CliEnvironment environment, string workingDirectory)
    {
        var command = new AuditCommand(output, environment, workingDirectory);
        var language = scan.Value(model.Language);
        try
        {
            return command.Run(
                scan.Value(model.Contract)!,
                scan.Value(model.Sarif),
                language,
                new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl)));
        }
#pragma warning disable CA1031 // Whatever stopped the run is told in the person's language, with its exit code.
        catch (Exception refusal)
#pragma warning restore CA1031
        {
            return new Refusals(command.Messages(language), errors).ExitCodeOf(refusal);
        }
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
        var messages = MessageBundle.ForCommandLine(environment.HelpLanguage());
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
