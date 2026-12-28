using System.CommandLine;
using System.CommandLine.Parsing;
using System.Reflection;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// Entry point and composition root of the command line (<c>foundry</c>): reads the command line with System.CommandLine,
/// wires the use cases of the application to the adapters of the infrastructure with constructors, and answers an exit
/// code. A command line it does not understand ends with exit code 64, laid out as picocli lays it out: the reason, then
/// the usage of the command on the error output (E1.6).
/// </summary>
internal static class FoundryCli
{
    /// <summary>Runs one command and answers its exit code.</summary>
    public static Task<int> RunAsync(string[] arguments, TextWriter output, TextWriter errors, IReadOnlyDictionary<string, string> variables, string workingDirectory, CancellationToken cancellation) =>
        RunAsync(arguments, output, errors, variables, workingDirectory, Version(), cancellation);

    public static async Task<int> RunAsync(string[] arguments, TextWriter output, TextWriter errors, IReadOnlyDictionary<string, string> variables, string workingDirectory, string version, CancellationToken cancellation)
    {
        var environment = new CliEnvironment(variables) { Version = version };
        var model = new CommandModel();
        // System.CommandLine routes the command; the options are read as picocli reads them (ArgumentScan).
        var routed = model.Root.Declared.Parse(arguments, new ParserConfiguration { ResponseFileTokenReplacer = null });
        var scan = ArgumentScan.Of(model, arguments);
        var command = routed.CommandResult.Command == scan.Command.Declared ? scan.Command : model.Root;
        var refusal = scan.Refusal ?? scan.Incomplete();
        if (refusal is not null)
        {
            await errors.WriteAsync(refusal + "\n" + UsageHelp.Of(Help(scan.Refusing, model, environment)));
            return scan.Refusing.UsageExitCode;
        }
        if (scan.Request is var (node, help))
        {
            // The usage of the command that was asked for it; only the version of the root has a text, the build's.
            await output.WriteAsync(help ? UsageHelp.Of(Help(node, model, environment)) : node == model.Root ? version + "\n" : string.Empty);
            return ExitCode.Valid;
        }
        if (command.Children.Count > 0)
        {
            var names = command.Children.Select(child => child.Name).ToList();
            await errors.WriteAsync("Missing command: " + string.Join(", ", names[..^1]) + (names.Count > 1 ? " or " : string.Empty) + names[^1] + "\n" + UsageHelp.Of(Help(command, model, environment)));
            return ExitCode.Usage;
        }
        return await ExecuteAsync(command, model, scan, output, errors, environment, workingDirectory, cancellation);
    }

    private static async Task<int> ExecuteAsync(CommandNode command, CommandModel model, ArgumentScan scan, TextWriter output, TextWriter errors, CliEnvironment environment, string workingDirectory, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested)
        {
            return ExitCode.Interrupted;
        }
        var files = new CommandFiles(workingDirectory);
        var run = Of(command, model, scan, output, errors, environment, files, workingDirectory);
        try
        {
            return await run.RunAsync(cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return ExitCode.Interrupted;
        }
#pragma warning disable CA1031 // Whatever stopped the run is told in the person's language, with its exit code.
        catch (Exception refusal)
#pragma warning restore CA1031
        {
            return new Refusals(run.Messages, errors).ExitCodeOf(refusal);
        }
        finally
        {
            (run as IDisposable)?.Dispose();
        }
    }

    private static ICommandRun Of(CommandNode command, CommandModel model, ArgumentScan scan, TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, string workingDirectory) =>
        command == model.Generate ? new GenerateCommand(output, errors, environment, workingDirectory, model, scan)
        : command == model.Audit ? new AuditCommand(output, environment, workingDirectory, model, scan)
        : command == model.Score ? new ScoreCommand(output, environment, workingDirectory, model, scan)
        : command == model.Traffic ? new TrafficCommand(output, environment, files, model, scan)
        : command == model.Divergences ? new DivergencesCommand(output, environment, files, model, scan)
        : command == model.Workflows ? new WorkflowsCommand(output, environment, files, model, scan)
        : command == model.Correction ? new CorrectionCommand(output, environment, files, model, scan)
        : command == model.PullRequest ? new PullRequestCommand(output, environment, files, model, scan)
        : command == model.ClientGenerate && scan.Flag(model.ClientProject) && scan.Value(model.ClientContract) is null ? new ClientProjectCommand(output, environment, files, model, scan, workingDirectory)
        : command == model.ClientGenerate ? new ClientGenerateCommand(output, environment, files, model, scan, workingDirectory)
        : command == model.Apis ? new ApisCommand(output, errors, environment, files, model, scan)
        : command == model.Call && scan.Flag(model.CallSchema) ? new OperationSchemaCommand(output, environment, files, model, scan)
        : command == model.Call && scan.Arguments.Count == 1 ? new OperationsCommand(output, errors, environment, files, model, scan)
        : command == model.Call ? new CallCommand(output, errors, environment, files, model, scan)
        : command == model.AgentDoc ? new AgentDocCommand(output, errors, environment, files, model, scan)
        : command == model.Migrate ? new MigrateCommand(new MigrateCommand.Outputs(output, errors, files), environment, model, scan, workingDirectory)
        : new ReviewCommand(output, environment, files, model, scan);

    /// <summary>The usage help of a command, in the language of <c>LANG</c>, the system's.</summary>
    private static CommandHelp Help(CommandNode command, CommandModel model, CliEnvironment environment)
    {
        var messages = MessageBundle.ForCommandLine(environment.HelpLanguage());
        var options = command.Options.Select(option =>
            option == command.Help ? new OptionHelp(["-h", "--help"], null, "Show this help message and exit.")
            : option == command.Version ? new OptionHelp(["-V", "--version"], null, "Print version information and exit.")
            : option.Help(messages.Raw)).ToList();
        // A command's subcommands are listed in the order they are added, except the methods of the review commands, which are sorted.
        IEnumerable<CommandNode> children = command == model.Review ? command.Children.OrderBy(child => child.Name, StringComparer.Ordinal) : command.Children;
        return new CommandHelp(command.Path, messages.Raw(command.DescriptionKey), options, [.. children.Select(child => (child.Name, messages.Raw(child.DescriptionKey)))])
        {
            Parameters = [.. ((ParameterModel?[])[.. command.Parameters, command.ContractArguments]).OfType<ParameterModel>().Select(parameter => (parameter.Shown, messages.Raw(parameter.DescriptionKey)))],
        };
    }

    private static string Version() =>
        typeof(FoundryCli).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
}
