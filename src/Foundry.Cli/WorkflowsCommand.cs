using Foundry.Toolkit.FoundryInstances;
using Foundry.Toolkit.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry workflows</c>: the Arazzo actions of the Workflows screen (E5.4) through the same HTTP resources.
/// <c>--from-traffic</c> builds the workflows the traffic of the team space correlates for the contract (E3.1), prints each
/// one with its checks and writes the file of each workflow whose checks pass; <c>--arazzo &lt;file&gt;</c> gives the steps of
/// an existing Arazzo document their examples (E3.8) and submits the proposal of the new ones. Exits <c>2</c> when the checks
/// of a workflow fail, so it is not written.
/// </summary>
internal sealed class WorkflowsCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        var fromTraffic = scan.Flag(model.FromTraffic);
        var arazzo = scan.Value(model.Arazzo);
        if (fromTraffic == (arazzo is not null))
        {
            throw new UsageRefusedException("usage.workflows");
        }
        using var foundry = FoundryConnection.Of(environment, model, scan, language);
        return fromTraffic ? await FromTrafficAsync(foundry, cancellation) : await ExamplesAsync(foundry, arazzo!, cancellation);
    }

    private async Task<int> FromTrafficAsync(FoundryInstance foundry, CancellationToken cancellation)
    {
        var contract = files.Sent(scan.Value(model.WorkflowContract)!);
        var header = scan.Value(model.Header);
        var preview = await foundry.TrafficWorkflowsAsync(contract, header, cancellation);
        preview.Path("workflows").Path("workflows").Elements().ToList().ForEach(found => Line(Messages.Text(
            "workflows.workflow",
            found.Path("workflow").Path("workflowId").AsText(),
            found.Path("journey").Path("correlation").AsText(),
            found.Path("journey").Path("sessions").AsInt(0),
            found.Path("workflow").Path("steps").Count)));
        if (preview.Path("deliveries").IsEmpty)
        {
            Line(Messages.Text("workflows.none"));
            return ExitCode.Valid;
        }
        var exitCode = ExitCode.Valid;
        foreach (var delivery in preview.Path("deliveries").Elements())
        {
            Line(Messages.Text("checks.heading") + " · " + delivery.Path("file").AsText());
            new CheckLines(Messages, output).Print(delivery.Path("checks"));
            if (delivery.Path("checks").Path("deliverable").AsBoolean(false))
            {
                Write(delivery.Path("file").AsText(), await foundry.TrafficWorkflowFileAsync(contract, header, delivery.Path("workflowId").AsText(), delivery.Path("digest").AsText(), cancellation));
            }
            else
            {
                Line(Messages.Text("workflows.blocked", delivery.Path("file").AsText()));
                exitCode = ExitCode.CheckFailed;
            }
        }
        return exitCode;
    }

    private async Task<int> ExamplesAsync(FoundryInstance foundry, string arazzo, CancellationToken cancellation)
    {
        var answer = await foundry.ArazzoExamplesAsync(files.Sent(scan.Value(model.WorkflowContract)!), files.Sent(arazzo), cancellation);
        answer.Path("examples").Path("workflows").Elements().ToList().ForEach(workflow =>
        {
            Line(Messages.Text("arazzo.workflow", workflow.Path("workflowId").AsText()));
            workflow.Path("steps").Elements().ToList().ForEach(step => Line(Messages.Text(
                "arazzo.step",
                step.Path("position").AsInt(0),
                step.Path("stepId").AsText(),
                step.Path("operation").AsText(),
                step.Path("example").AsText("—"),
                step.Path("reuse").AsText(string.Empty))));
        });
        Line(answer.Path("proposal").Path("proposalId").IsTextual
            ? Messages.Text("arazzo.proposal", answer.Path("proposal").Path("proposalId").AsText())
            : Messages.Text("arazzo.nothing"));
        return ExitCode.Valid;
    }

    private void Write(string file, string content)
    {
        var written = files.Under(scan.Value(model.OutputDirectory), file) ?? throw new UsageRefusedException("usage.unsafe-file", file);
        CommandFiles.WriteText(written, content);
        Line(Messages.Text("report.written", written));
    }

    private void Line(string text) => output.Write(text + "\n");
}
