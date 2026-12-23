using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry migrate &lt;api&gt; --to &lt;version&gt; [--json]</c> (FR-505, EP-005-S08): lists the lines of the repository it runs in
/// that a breaking change of the version aimed at touches, with their count, and what the compiler cannot tell. It writes
/// nothing in the repository: the code is compiled in a copy, which is then removed. It prints lines
/// (<see cref="MigrationLines"/>) or, with <c>--json</c>, one document (<see cref="MigrationReport"/>), which then also tells
/// why there is no list. The exit code is 0 for a list, whatever it holds, <see cref="ExitCode.Usage"/> for a command it does
/// not accept and <see cref="ExitCode.Impossible"/> when no list could be made: a failure is never an empty list.
/// </summary>
internal sealed class MigrateCommand(MigrateCommand.Outputs outputs, CliEnvironment environment, CommandModel model, ArgumentScan scan, string workingDirectory) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var (code, report) = await ReportOf(cancellation);
        if (scan.Flag(model.MigrateJson))
        {
            await outputs.Output.WriteAsync(report.Document());
            return code;
        }
        await (report.Refusal is null ? outputs.Output : outputs.Errors).WriteAsync(string.Concat(new MigrationLines(Messages).Of(report).Select(line => line + "\n")));
        return code;
    }

    /// <summary>The list, or what stopped it, but the person who interrupts it.</summary>
    private async Task<(int Code, MigrationReport Report)> ReportOf(CancellationToken cancellation)
    {
        var (api, version) = (scan.Argument!, scan.Value(model.MigrateTo)!);
        try
        {
            if (string.IsNullOrWhiteSpace(api) || string.IsNullOrWhiteSpace(version))
            {
                throw new UsageRefusedException("usage.migrate");
            }
            using var foundry = FoundryConnection.Connected(environment, model, scan, outputs.Files);
            var migrating = ClientGenerationModule.Migrating(foundry, environment.Value(null, "PATH"), workingDirectory);
            return (ExitCode.Valid, MigrationReport.Of(await migrating.HandleAsync(new ListTouchedCallsQuery(new ApiName(api), new ApiVersion(version)), cancellation)));
        }
#pragma warning disable CA1031 // Whatever stopped the list is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var usage = refusal is UsageRefusedException;
            return (usage ? ExitCode.Usage : ExitCode.Impossible, new MigrationReport(usage ? CallReport.UsageError : CallReport.Unavailable, api, null, version) { Refusal = new MigrationRefusals(Messages).Of(refusal) });
        }
    }

    /// <summary>Where the command writes, and the files the connection reads.</summary>
    internal sealed record Outputs(TextWriter Output, TextWriter Errors, CommandFiles Files);
}
