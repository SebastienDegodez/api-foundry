using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; [values] [--field value]</c> (FR-501, FR-502, FR-503): calls an operation of any
/// API of the internal view of the catalogue on the mock of its API, its one target, and prints the answer on one line, which
/// names that target, or, with <c>--json</c>, as one document for an agent (<see cref="CallReport"/>), which then also tells
/// why a call has no answer: nothing goes to the error output. The operation is named as <c>foundry client generate --ops</c>
/// names it; its path takes the values in order, its query, its headers and its body the named fields, as the contract declares
/// them. The person's token goes to the Foundry instance alone. The exit codes tell what became of the call
/// (<see cref="ExitCode.CallUsage"/>, <see cref="ExitCode.CallDeclaredError"/>, <see cref="ExitCode.CallUnexpected"/>).
/// </summary>
internal sealed class CallCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    private const int FirstServerError = 500;

    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var asJson = scan.Flag(model.CallJson);
        var arguments = new CallArguments([.. scan.ContractValues], [.. scan.ContractFields.Select(field => new CallOption(field.Name, field.Value))]);
        var query = new CallOperationQuery(new ApiName(scan.Arguments[0]), new OperationId(scan.Arguments[1]), arguments);
        try
        {
            using var foundry = FoundryConnection.Of(environment, model, scan, environment.Language(null), files);
            var called = await CatalogueModule.Calling(foundry).HandleAsync(query, cancellation);
            var report = CallReport.Of(query, called);
            await output.WriteAsync(asJson ? report.Document() : MockAnswerLine.Of(report, Messages) + "\n");
            return CodeOf(called);
        }
        catch (Exception refusal) when (RefusalOf(refusal) is not null)
        {
            var (code, reason, message) = RefusalOf(refusal)!.Value;
            await (asJson ? output : errors).WriteAsync(asJson ? Refused(query, code, reason, message).Document() : TerminalText.Of(message) + "\n");
            return code;
        }
    }

    private static int CodeOf(CalledOperationViewModel called) => called.Outcome switch
    {
        CallOutcome.Success => ExitCode.Valid,
        CallOutcome.DeclaredError when called.Answer.Status < FirstServerError => ExitCode.CallDeclaredError,
        _ => ExitCode.CallUnexpected,
    };

    private static CallReport Refused(CallOperationQuery query, int code, string reason, string message) =>
        new(code == ExitCode.CallUsage ? CallReport.UsageError : CallReport.Unavailable, query.Api.Value, query.Operation.Text)
        {
            Refusal = new CallRefusalReport(reason, message),
        };

    /// <summary>What a refusal of the call is told as, the code of its reason and its exit code; none for a failure of another kind.</summary>
    private (int Code, string Reason, string Message)? RefusalOf(Exception refusal) => refusal switch
    {
        UsageRefusedException usage => (ExitCode.CallUsage, usage.Message, usage.MessageIn(Messages)),
        OperationNotFoundException unknown => (ExitCode.CallUsage, OperationNotFoundException.Reason, Messages.Text("call.operationUnknown", unknown.Operation, unknown.Api.Value)),
        ApiWithoutOwnerException common => Told(ExitCode.CallUsage, ApiWithoutOwnerException.Reason, common.Api.Value),
        CallArgumentRefusedException refused => Told(ExitCode.CallUsage, CallArgumentRefusedException.Reason + "." + refused.Flaw, refused.Argument, refused.Expected),
        DeclaredResponsesUnknownException unread => Told(ExitCode.CallUnexpected, DeclaredResponsesUnknownException.Reason, unread.Api.Value),
        MockAddressUnknownException => Told(ExitCode.CallUnexpected, MockAddressUnknownException.Reason),
        MockUnreachableException => Told(ExitCode.CallUnexpected, MockUnreachableException.Reason),
        FoundryUnreachableException unreachable => Told(ExitCode.CallUnexpected, "FoundryUnreachable", unreachable.Address),
        FoundryRefusedException refused => (
            refused.Status >= FirstServerError ? ExitCode.CallUnexpected : ExitCode.CallUsage,
            string.IsNullOrWhiteSpace(refused.Reason) ? InstanceRefused : refused.Reason,
            string.IsNullOrWhiteSpace(refused.Message) ? Messages.Text(InstanceRefused, refused.Status) : refused.Message),
        _ => null,
    };

    private const string InstanceRefused = "FoundryRefused";

    /// <summary>A refusal whose message is kept under the code of its reason.</summary>
    private (int Code, string Reason, string Message) Told(int code, string reason, params object[] parameters) => (code, reason, Messages.Text(reason, parameters));
}
