using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The list of <c>foundry call &lt;api&gt;</c> as lines (FR-501): the API, its version and how many operations it has, then each
/// group and its operations with the arguments of a call, <c>refunds.create (paymentId, amount, currency, reason)</c>, one the
/// contract does not require between brackets. An operation the contract gives no <c>operationId</c> is named by its verb and path
/// and says that no call takes it, as one that requires a cookie. Everything the contract holds is untrusted: <see cref="TerminalText"/>.
/// </summary>
internal sealed class OperationLines(MessageBundle messages)
{
    private const string Indent = "  ";

    public IEnumerable<string> Of(OperationListReport report) => report.Refusal is { } refusal
        ? [TerminalText.Of(refusal.Message)]
        : [Heading(report), .. report.Groups!.SelectMany(group => (IEnumerable<string>)[NameOf(group), .. group.Operations.Select(Line)])];

    private string Heading(OperationListReport report) =>
        TerminalText.Of(report.Api + " v" + report.Version) + " · " + messages.Text("operations.count", report.Groups!.Sum(group => group.Operations.Count));

    private string NameOf(OperationGroupReport group) => group.Group is { } name ? TerminalText.Of(name) : messages.Text("operations.noGroup");

    private string Line(ListedOperationReport operation) =>
        Indent + TerminalText.Of(operation.Operation ?? operation.Key) + Arguments(operation) + NotCallable(operation);

    /// <summary>Why no call takes the operation: no name to call it by, else a field no call sends.</summary>
    private string NotCallable(ListedOperationReport operation) => operation switch
    {
        { Callable: true } => string.Empty,
        { Operation: null } => " · " + messages.Text("operations.notCallable"),
        _ => " · " + messages.Text("operations.neverSent"),
    };

    private static string Arguments(ListedOperationReport operation) => operation.Arguments.Count == 0
        ? string.Empty
        : " (" + string.Join(", ", operation.Arguments.Select(argument => TerminalText.Of(argument.Required ? argument.Name : "[" + argument.Name + "]"))) + ")";
}
