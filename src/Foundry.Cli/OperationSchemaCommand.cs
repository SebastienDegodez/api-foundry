using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; --schema</c> (P5.3): sends nothing to the mock nor to the recette and writes one document,
/// <see cref="OperationSchemaReport"/>, of what the operation takes and gives. What stopped it is told there too, by the reason and with
/// the exit code a call has. It takes no value for the contract: without that, a contract with a field named <c>schema</c> would
/// have its call answered 0 though nothing was sent.
/// </summary>
internal sealed class OperationSchemaCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var (code, report) = await ReportOf(scan.Arguments[0], scan.Arguments.ElementAtOrDefault(1), cancellation);
        await output.WriteAsync(report.Document());
        return code;
    }

    /// <summary>The description, or what stopped it, but the person who interrupts it.</summary>
    private async Task<(int Code, OperationSchemaReport Report)> ReportOf(string api, string? operation, CancellationToken cancellation)
    {
        try
        {
            CallTargetOption.Of(scan.Value(model.CallTarget));
            var named = Alone(api, operation);
            using var foundry = FoundryConnection.Connected(environment, model, scan, files);
            var described = await CatalogueModule.DescribingOperation(foundry).HandleAsync(new DescribeOperationQuery(new ApiName(api), new OperationId(named)), cancellation);
            return (ExitCode.Valid, OperationSchemaReport.Of(api, named, described, new CallUsage(model).Of(api, named, described), NoticesOf(described)));
        }
#pragma warning disable CA1031 // Whatever stopped the description is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var (code, reason, message) = new CallRefusals(Messages, "DescribingFailed").Of(refusal);
            return (code, OperationSchemaReport.Refused(api, operation, code == ExitCode.CallUsage, new CallRefusalReport(reason, message)));
        }
    }

    /// <summary>The operation, named and without any value for the contract.</summary>
    private string Alone(string api, string? operation)
    {
        if (operation is null)
        {
            throw new UsageRefusedException("call.schemaOperation", ShellWord.Of(api));
        }
        return scan.ContractValues.Count + scan.ContractFields.Count == 0 ? operation : throw new UsageRefusedException("call.schemaAlone");
    }

    private List<CallNoticeReport>? NoticesOf(DescribedOperationViewModel described) =>
        described.Notices.Count == 0 ? null : [.. described.Notices.Select(notice => new CallNoticeReport("Operation" + notice, Messages.Text("Operation" + notice)))];
}
