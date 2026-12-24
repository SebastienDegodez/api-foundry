using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; [--json]</c>, without an operation (FR-501): calls nothing and lists the operations of the version
/// in force of the API, by group, each with the arguments a call of it takes, as lines (<see cref="OperationLines"/>) or as one
/// document (<see cref="OperationListReport"/>). It answers with the exit codes of <c>foundry call</c>: 0 for the list,
/// <see cref="ExitCode.CallUsage"/> for an API it does not call or a target that does not exist, <see cref="ExitCode.CallUnexpected"/> without an answer of the
/// instance.
/// </summary>
internal sealed class OperationsCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var (code, report) = await ReportOf(scan.Arguments[0], cancellation);
        if (scan.Flag(model.CallJson))
        {
            await output.WriteAsync(report.Document());
            return code;
        }
        await (report.Refusal is null ? output : errors).WriteAsync(string.Concat(new OperationLines(Messages).Of(report).Select(line => line + "\n")));
        return code;
    }

    /// <summary>The list, or what stopped it, but the person who interrupts it.</summary>
    private async Task<(int Code, OperationListReport Report)> ReportOf(string api, CancellationToken cancellation)
    {
        try
        {
            CallTargetOption.Of(scan.Value(model.CallTarget));
            using var foundry = FoundryConnection.Connected(environment, model, scan, files);
            var listed = await CatalogueModule.ListingOperations(foundry).HandleAsync(new ListCallableOperationsQuery(new ApiName(api)), cancellation);
            return (ExitCode.Valid, OperationListReport.Of(api, listed));
        }
#pragma warning disable CA1031 // Whatever stopped the list is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var (code, reason, message) = new CallRefusals(Messages, "ListingFailed").Of(refusal);
            return (code, OperationListReport.Refused(api, code == ExitCode.CallUsage, new CallRefusalReport(reason, message)));
        }
    }
}
