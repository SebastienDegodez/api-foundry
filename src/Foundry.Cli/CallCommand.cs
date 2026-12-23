using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry call &lt;api&gt; &lt;operation&gt; [values] [--field value]</c> (FR-501, FR-502, FR-503): calls an operation of any
/// API of the internal view of the catalogue on the mock of its API or, with <c>--target recette</c>, on the recette its owner
/// team declared, the only two targets (<see cref="CallTargetOption"/>), and prints the answer on one line, which names the
/// target, or, with <c>--json</c>, as one document for an agent (<see cref="CallReport"/>), which then also tells
/// why a call has no answer: nothing goes to the error output. The operation is named as <c>foundry client generate --ops</c>
/// names it; its path takes the values in order, its query, its headers and its body the named fields, as the contract declares
/// them. The person's token goes to the Foundry instance alone, their secret (<see cref="RecetteSecretVariable"/>) to the recette
/// alone. The exit codes tell what became of the call
/// (<see cref="ExitCode.CallUsage"/>, <see cref="ExitCode.CallDeclaredError"/>, <see cref="ExitCode.CallUnexpected"/>).
/// Without an operation, <see cref="OperationsCommand"/> answers.
/// </summary>
internal sealed class CallCommand(TextWriter output, TextWriter errors, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var asJson = scan.Flag(model.CallJson);
        var arguments = new CallArguments([.. scan.ContractValues], [.. scan.ContractFields.Select(field => new CallOption(field.Name, field.Value))]);
        var query = new CallOperationQuery(new ApiName(scan.Arguments[0]), new OperationId(scan.Arguments[1]), arguments);
        var (code, report) = await ReportOf(query, cancellation);
        var unanswered = report.Refusal is not null && !asJson;
        await (unanswered ? errors : output).WriteAsync(asJson ? report.Document() : LineOf(report) + "\n");
        return code;
    }

    private string LineOf(CallReport report) => report.Refusal is { } refusal ? TerminalText.Of(refusal.Message) : AnswerLine.Of(report, Messages);

    /// <summary>What became of the call, whatever stopped it, but the person who interrupts it.</summary>
    private async Task<(int Code, CallReport Report)> ReportOf(CallOperationQuery query, CancellationToken cancellation)
    {
        var target = CallReport.NoTarget;
        try
        {
            target = CallTargetOption.Of(scan.Value(model.CallTarget));
            var called = await (target == CallTargetOption.Recette ? OnRecetteAsync(query, cancellation) : OnMockAsync(query, cancellation));
            return (CodeOf(called), CallReport.Of(query, called) with { Target = target, Notices = NoticesOf(query, called) });
        }
#pragma warning disable CA1031 // Whatever stopped the call is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested)
#pragma warning restore CA1031
        {
            var (code, reason, message) = new CallRefusals(Messages, target == CallTargetOption.Recette ? "RecetteCallFailed" : "CallFailed").Of(refusal);
            return (code, Refused(query, code, reason, message) with { Target = target });
        }
    }

    private async Task<CalledOperationViewModel> OnMockAsync(CallOperationQuery query, CancellationToken cancellation)
    {
        using var foundry = FoundryConnection.Connected(environment, model, scan, files);
        return await CatalogueModule.Calling(foundry).HandleAsync(query, cancellation);
    }

    /// <summary>The call on the recette; without a secret that can be sent, nobody is asked anything.</summary>
    private async Task<CalledOperationViewModel> OnRecetteAsync(CallOperationQuery query, CancellationToken cancellation)
    {
        var secret = RecetteSecretVariable.Read(environment, query.Api);
        using var foundry = FoundryConnection.Connected(environment, model, scan, files);
        return await CatalogueModule.CallingRecette(foundry).HandleAsync(new CallRecetteOperationQuery(query, secret), cancellation);
    }

    private List<CallNoticeReport>? NoticesOf(CallOperationQuery query, CalledOperationViewModel called) =>
        called.Notices.Count == 0 ? null : [.. called.Notices.Select(notice => new CallNoticeReport("Recette" + notice, Messages.Text("Recette" + notice, RecetteSecretVariable.Of(query.Api))))];

    private static int CodeOf(CalledOperationViewModel called) => called.Outcome switch
    {
        CallOutcome.Success => ExitCode.Valid,
        CallOutcome.DeclaredError when called.Answer.Status < CallRefusals.FirstServerError => ExitCode.CallDeclaredError,
        _ => ExitCode.CallUnexpected,
    };

    private static CallReport Refused(CallOperationQuery query, int code, string reason, string message) =>
        new(code == ExitCode.CallUsage ? CallReport.UsageError : CallReport.Unavailable, query.Api.Value, query.Operation.Text)
        {
            Refusal = new CallRefusalReport(reason, message),
        };
}
