using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; [values] [--field value]</c> (FR-501, FR-502): calls an operation of any API
/// of the internal view of the catalogue on the mock of its API, its one target, and prints the answer on one line, which
/// names that target. The operation is named as <c>foundry client generate --ops</c> names it; its path takes the values in
/// order, its query, its headers and its body the named fields, as the contract declares them. The person's token goes to the
/// Foundry instance alone. The exit codes tell what became of the call (<see cref="ExitCode.CallUsage"/>,
/// <see cref="ExitCode.CallRefused"/>, <see cref="ExitCode.CallUnavailable"/>).
/// </summary>
internal sealed class CallCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        try
        {
            using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
            var arguments = new CallArguments([.. scan.ContractValues], [.. scan.ContractFields.Select(field => new CallOption(field.Name, field.Value))]);
            var query = new CallOperationQuery(new ApiName(scan.Arguments[0]), new OperationId(scan.Arguments[1]), arguments);
            var answer = await CatalogueModule.Calling(foundry).HandleAsync(query, cancellation);
            await output.WriteAsync(MockAnswerLine.Of(answer.Answer) + "\n");
            return CodeOf(answer.Answer.Status);
        }
        catch (Exception refusal) when (RefusalOf(refusal) is not null)
        {
            var (code, message) = RefusalOf(refusal)!.Value;
            await errors.WriteAsync(TerminalText.Of(message) + "\n");
            return code;
        }
    }

    private static int CodeOf(int status) => status switch
    {
        >= 500 => ExitCode.CallUnavailable,
        >= 400 => ExitCode.CallRefused,
        _ => ExitCode.Valid,
    };

    /// <summary>What a refusal of the call is told as, and its exit code; none for a failure of another kind.</summary>
    private (int Code, string Message)? RefusalOf(Exception refusal) => refusal switch
    {
        UsageRefusedException usage => (ExitCode.CallUsage, usage.MessageIn(Messages)),
        OperationNotFoundException unknown => (ExitCode.CallUsage, Messages.Text("call.operationUnknown", unknown.Operation, unknown.Api.Value)),
        ApiWithoutOwnerException common => (ExitCode.CallUsage, Messages.Text(ApiWithoutOwnerException.Reason, common.Api.Value)),
        CallArgumentRefusedException refused => (ExitCode.CallUsage, Messages.Text(CallArgumentRefusedException.Reason + "." + refused.Flaw, refused.Argument, refused.Expected)),
        MockAddressUnknownException => (ExitCode.CallUnavailable, Messages.Text(MockAddressUnknownException.Reason)),
        MockUnreachableException => (ExitCode.CallUnavailable, Messages.Text(MockUnreachableException.Reason)),
        FoundryUnreachableException unreachable => (ExitCode.CallUnavailable, Messages.Text("FoundryUnreachable", unreachable.Address)),
        FoundryRefusedException refused => (
            refused.Status >= 500 ? ExitCode.CallUnavailable : ExitCode.CallUsage,
            string.IsNullOrWhiteSpace(refused.Message) ? Messages.Text("FoundryRefused", refused.Status) : refused.Message),
        _ => null,
    };
}
