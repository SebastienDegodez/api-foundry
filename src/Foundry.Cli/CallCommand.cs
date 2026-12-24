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
/// team declared, the only two targets (<see cref="CallTargetOption"/>), where it writes only with <c>--allow-write</c> (FR-506), and prints the answer on one line, which names the
/// target, or, with <c>--json</c>, as one document for an agent (<see cref="CallReport"/>), which then also tells
/// why a call has no answer: nothing goes to the error output. The operation is named as <c>foundry client generate --ops</c>
/// names it; its path takes the values in order, its query, its headers and its body the named fields, as the contract declares
/// them. The person's token goes to the Foundry instance alone, their secret (<see cref="RecetteSecrets"/>) to the recette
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
        await (unanswered ? errors : output).WriteAsync(Written(report));
        return code;
    }

    /// <summary>The report as it is printed: its document, or its line.</summary>
    private string Written(CallReport report) => scan.Flag(model.CallJson) ? report.Document() : LineOf(report) + "\n";

    private string LineOf(CallReport report) => report.Refusal is { } refusal ? TerminalText.Of(refusal.Message) : AnswerLine.Of(report, Messages);

    /// <summary>What became of the call, whatever stopped it; the person who interrupts it is told only of a write that may have been done.</summary>
    private async Task<(int Code, CallReport Report)> ReportOf(CallOperationQuery query, CancellationToken cancellation)
    {
        var target = CallReport.NoTarget;
        try
        {
            target = CallTargetOption.Of(scan.Value(model.CallTarget));
            return await (target == CallTargetOption.Recette ? OnRecetteAsync(query, cancellation) : OnMockAsync(query, cancellation));
        }
#pragma warning disable CA1031 // Whatever stopped the call is told in its report, with its exit code.
        catch (Exception refusal) when (!cancellation.IsCancellationRequested || refusal is RecetteWriteUnconfirmedException)
#pragma warning restore CA1031
        {
            var (code, reason, message) = new CallRefusals(Messages, target == CallTargetOption.Recette ? "RecetteCallFailed" : "CallFailed").Of(refusal);
            return (code, Refused(query, code, reason, message) with { Target = target });
        }
    }

    private async Task<(int Code, CallReport Report)> OnMockAsync(CallOperationQuery query, CancellationToken cancellation)
    {
        using var foundry = FoundryConnection.Connected(environment, model, scan, files);
        var called = await CatalogueModule.Calling(foundry).HandleAsync(query, cancellation);
        return (CodeOf(called), CallReport.Of(query, called));
    }

    /// <summary>The call on the recette, a write only with <c>--allow-write</c> (FR-506); without a secret that can be sent, nothing is.</summary>
    private async Task<(int Code, CallReport Report)> OnRecetteAsync(CallOperationQuery query, CancellationToken cancellation)
    {
        var offered = RecetteSecrets.Offered(environment, query.Api);
        using var foundry = FoundryConnection.Secured(environment, model, scan, files);
        try
        {
            var called = await CatalogueModule.CallingRecette(foundry).HandleAsync(new CallRecetteOperationQuery(query, offered, scan.Flag(model.CallAllowWrite)), cancellation);
            var report = CallReport.Of(query, called) with { Target = CallTargetOption.Recette, Notices = NoticesOf(query, called.Notices) };
            return (CodeOf(called), Told(report, offered.Usable()) ? Withheld(query, report, called.Notices) : report);
        }
        catch (RecetteSecretRefusedException refused)
        {
            throw RecetteSecrets.Refused(refused.Flaw, query.Api);
        }
    }

    /// <summary>
    /// The last look, at what is about to be printed (NFR-04): whether it repeats a part of the secret more than the words of the
    /// command itself do, by an escape, a path, a count or a mark of punctuation no value of the answer holds.
    /// </summary>
    private bool Told(CallReport report, RecetteSecret secret) => secret.IsRepeatedIn(Written(report), Written(report.WithoutAnswer()));

    private CallReport Withheld(CallOperationQuery query, CallReport report, IReadOnlyList<CallNotice> notices) =>
        report.WithoutAnswer() with { Notices = NoticesOf(query, [.. notices.Where(notice => notice == CallNotice.AccessRefused), CallNotice.AnswerWithheld]) };

    private List<CallNoticeReport>? NoticesOf(CallOperationQuery query, IReadOnlyList<CallNotice> notices) =>
        notices.Count == 0 ? null : [.. notices.Select(notice => new CallNoticeReport("Recette" + notice, Messages.Text("Recette" + notice, RecetteSecretVariable.Of(query.Api).Name)))];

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
