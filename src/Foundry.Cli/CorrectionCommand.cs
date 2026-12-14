using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry correction --contract &lt;key&gt;</c>: the corrected version of an audited contract, as zone 4 of the Audit screen
/// previews it (E1.9, E1.15, E5.4): what is corrected, the patch's size, its target and its checks; <c>--open</c> then opens
/// its pull request, holding the patch just previewed (its digest). Exits <c>2</c> when its checks fail, <c>1</c> when
/// Foundry refuses (a secondary source, a correction changed since).
/// </summary>
internal sealed class CorrectionCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun
{
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var contract = scan.Value(model.CorrectionContract)!;
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        using var foundry = FoundryConnection.Of(environment, model, scan, language, files);
        var preview = await foundry.CorrectionAsync(contract, cancellation);
        Line(Messages.Text("correction.heading", preview.Path("contract").AsText(), preview.Path("apiName").AsText(), preview.Path("apiVersion").AsText(), preview.Path("corrected").AsLong(0), preview.Path("addedLines").AsInt(0), preview.Path("removedLines").AsInt(0)));
        preview.Path("corrections").Elements().ToList().ForEach(correction =>
            Line(Messages.Text("correction.finding", correction.Path("outcome").AsText(), correction.Path("rule").AsText(), correction.Path("site").AsText(), correction.Path("line").AsInt(0))));
        var target = preview.Path("target");
        Line(Messages.Text("correction.target", target.Path("forge").AsText(), target.Path("repository").AsText(), target.Path("base").AsText(), preview.Path("branch").AsText(), preview.Path("title").AsText()));
        Line(Messages.Text("checks.heading"));
        new CheckLines(Messages, output).Print(preview.Path("checks"));
        if (!preview.Path("deliverable").AsBoolean(false))
        {
            Line(Messages.Text("correction.blocked"));
            return ExitCode.CheckFailed;
        }
        if (!scan.Flag(model.Open))
        {
            Line(Messages.Text("correction.next", contract));
            return ExitCode.Valid;
        }
        var opened = await foundry.OpenCorrectionAsync(contract, preview.Path("digest").AsText(), cancellation);
        Line(Messages.Text("pr.opened", opened.Path("address").AsText(), opened.Path("branch").AsText()));
        return ExitCode.Valid;
    }

    private void Line(string text) => output.Write(text + "\n");
}
