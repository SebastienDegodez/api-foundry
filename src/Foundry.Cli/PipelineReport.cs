using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Toolkit.Messages;

namespace Foundry.Cli;

/// <summary>
/// Prints what a pipeline run answered, in the person's language: the coverage of each operation and its summary, why a message of an API of events, an operation of a GraphQL one or a method of a gRPC service has no example, and where the mock of a GraphQL one always gives the first (E1.11), each
/// error response expected and not declared, the verdict of each check with its findings, the notes on the values when
/// there are any (what remains to complete), the dispatchers deduced, to review, with the examples no request reaches, the
/// declared error responses given no example because no request of the contract reaches them, and the dispatchers kept
/// (#626), then what was written, or the failed checks on the error output. Codes, paths, operation
/// keys and rules are printed as they are.
/// </summary>
internal sealed class PipelineReport(MessageBundle messages, TextWriter output, TextWriter errors)
{
    public void Print(PipelineGenerationReport result)
    {
        var overview = result.Overview;
        Out(messages.Text("report.api", overview.ApiName, overview.ApiVersion));
        var coverage = result.Coverage;
        coverage.Operations.ToList().ForEach(operation => Out(Line(operation)));
        Out(overview.Kind switch
        {
            ContractKind.Events => messages.Text("coverage.messages", coverage.WithNominal(), coverage.OperationCount()),
            ContractKind.GraphQl => messages.Text("coverage.graphql", coverage.WithNominal(), coverage.OperationCount()),
            ContractKind.Grpc => messages.Text("coverage.grpc", coverage.WithNominal(), coverage.OperationCount()),
            _ => messages.Text("coverage.summary", coverage.WithNominal(), coverage.OperationCount(), coverage.WithError()),
        });
        result.LeftOut.ToList().ForEach(gap => Out(messages.Text(
            "report.left-out", gap.Field.Length == 0 ? gap.Operation.Value : gap.Operation.Value + " " + gap.Field, messages.Required("gap." + gap.Reason))));
        result.FirstExampleAlways.ToList().ForEach(operation => Out(messages.Text("report.first-example-always", operation)));
        result.UndeclaredErrors.ToList().ForEach(error => Out(messages.Text("report.undeclared-error", error.Operation, error.Status)));
        Out(messages.Text("checks.heading"));
        result.Verdict.Checks.ToList().ForEach(Print);
        Print(result.Notes);
        Print(result.Dispatchers);
    }

    /// <summary>What was written: exit code 0.</summary>
    public int Written(IEnumerable<string> files)
    {
        files.ToList().ForEach(file => Out(messages.Text("report.written", file)));
        return ExitCode.Valid;
    }

    /// <summary>
    /// What merging into the API's files wrote, and each file left as it is because nothing was new for it (#624, #626):
    /// exit code 0 when a file was written, 3 when none was.
    /// </summary>
    public int Merged(IReadOnlyList<string> written, IReadOnlyList<string> untouched)
    {
        untouched.ToList().ForEach(file => Out(messages.Text("report.nothing-new", file)));
        return written.Count > 0 ? Written(written) : ExitCode.NothingNew;
    }

    /// <summary>The failed checks, named, and nothing written: exit code 2.</summary>
    public int NotWritten(DeliveryVerdict verdict)
    {
        verdict.Checks.Where(check => check.HasFailed()).ToList().ForEach(PrintFailed);
        errors.Write(messages.Text("report.nothing-written") + "\n");
        return ExitCode.CheckFailed;
    }

    private void PrintFailed(CheckVerdict check)
    {
        errors.Write(messages.Text("report.check-failed", Label(check)) + "\n");
        check.Findings.ToList().ForEach(finding => errors.Write("  " + Finding(finding) + "\n"));
    }

    private string Line(OperationCoverage operation)
    {
        var techniques = operation.Techniques.Count == 0 ? messages.Text("coverage.no-technique") : string.Join(", ", operation.Techniques.Select(technique => technique.Value));
        return messages.Text("coverage.operation", operation.Operation.Value, techniques);
    }

    private void Print(CheckVerdict check)
    {
        Out("  " + messages.Text("check.line", Label(check), messages.Text("outcome." + check.Outcome)));
        check.Findings.ToList().ForEach(finding => Out("    " + Finding(finding)));
    }

    private void Print(ValueNotesReportViewModel notes)
    {
        if (notes.Notes.Count == 0)
        {
            return;
        }

        Out(messages.Text("notes.heading"));
        notes.Notes.ToList().ForEach(note => Out("  " + messages.Text(
            "note.line", note.Item.Operation.Value, note.Item.ItemName.Value, note.Path, messages.Required("note." + note.Reason))));
    }

    private void Print(DispatchersViewModel dispatchers)
    {
        if (dispatchers.IsEmpty())
        {
            return;
        }

        Out(messages.Text("dispatchers.heading"));
        dispatchers.Written.ToList().ForEach(Print);
        dispatchers.Unreachable.ToList().ForEach(example => Out("  " + messages.Text("dispatcher.unreachable", example.Operation, example.Example, example.Reached)));
        dispatchers.NotGenerated.ToList().ForEach(error => Out("  " + messages.Text(
            "dispatcher.not-generated", error.Operation, error.Status, messages.Required("unreachable." + error.Reason))));
        dispatchers.Fixed.ToList().ForEach(kept => Out("  " + messages.Text("dispatcher.kept", kept.Operation, kept.File)));
    }

    private void Print(WrittenDispatcherViewModel dispatcher)
    {
        Out("  " + messages.Text("dispatcher.operation", dispatcher.Operation, dispatcher.Dispatcher));
        dispatcher.Rule.ToList().ForEach(line => Out("    " + line));
    }

    private string Label(CheckVerdict check) => messages.Text("check." + check.Check);

    private string Finding(CheckIssue finding) => messages.Text("finding." + finding.Reason, finding.Path, finding.Detail);

    private void Out(string line) => output.Write(line + "\n");
}
