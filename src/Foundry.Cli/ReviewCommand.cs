using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry review</c>: every action of the Review screen and of the delivery preview as a command (E5.4), on a proposal of
/// the shared Foundry instance (<c>--foundry-url</c>, else <c>FOUNDRY_URL</c>; the person's bearer token in
/// <c>FOUNDRY_TOKEN</c>). Each command calls the HTTP resource the screen calls, so it runs the same use case and journals the
/// same decision. An item is its number in the proposal, as <c>foundry review list</c> and the screen show it. It translates
/// options into requests and holds no business rule.
/// </summary>
internal sealed class ReviewCommand(TextWriter output, CliEnvironment environment, CommandFiles files, CommandModel model, ArgumentScan scan) : ICommandRun, IDisposable
{
    private FoundryInstance? instance;

    /// <summary>The person's language: <c>--language</c>, else <c>LANG</c>; <c>LANG</c> alone until the command reads its options.</summary>
    public MessageBundle Messages { get; private set; } = MessageBundle.ForCommandLine(environment.Language(null));

    private string ProposalId => scan.Value(model.Proposal)!;

    public Task<int> RunAsync(CancellationToken cancellation)
    {
        var command = scan.Command;
        return command == model.List ? ListAsync(cancellation)
            : command == model.Accept ? DecideAsync("accept", [], cancellation)
            : command == model.Correct ? DecideAsync("correct", [new("path", scan.Value(model.Path)!), new("value", scan.Value(model.Value)!)], cancellation)
            : command == model.Reject ? RejectAsync(cancellation)
            : command == model.Approve ? ApproveAsync(cancellation)
            : command == model.Download ? DownloadAsync(cancellation)
            : command == model.Describe ? DescribeAsync(cancellation)
            : PreviewAsync(cancellation);
    }

    public void Dispose() => instance?.Dispose();

    private async Task<int> ListAsync(CancellationToken cancellation)
    {
        var proposal = await Instance().ProposalAsync(ProposalId, cancellation);
        Line(Messages.Text("review.heading", proposal.Path("proposalId").AsText(), proposal.Path("apiName").AsText(), proposal.Path("apiVersion").AsText()));
        if (proposal.Path("thresholdInvalid").AsBoolean(false))
        {
            Line(Messages.Text("review.thresholdInvalid", proposal.Path("threshold").AsText()));
        }
        var items = Items(proposal);
        for (var index = 0; index < items.Count; index++)
        {
            Line(ItemLine(index + 1, items[index]));
        }
        Line(Summary(items));
        if (await AutomaticMergeAsync(Instance(), ProposalId, cancellation) is { } merge)
        {
            Line(merge);
        }
        return ExitCode.Valid;
    }

    private Task<int> RejectAsync(CancellationToken cancellation)
    {
        var reason = scan.Value(model.Reason)!;
        return string.IsNullOrWhiteSpace(reason) ? throw new UsageRefusedException("usage.reason") : DecideAsync("reject", [new("reason", reason)], cancellation);
    }

    private async Task<int> ApproveAsync(CancellationToken cancellation)
    {
        var proposal = await Instance().ApproveAsync(ProposalId, cancellation);
        Line(Messages.Text("review.approved", proposal.Path("proposalId").AsText()));
        return ExitCode.Valid;
    }

    private async Task<int> DownloadAsync(CancellationToken cancellation)
    {
        var archive = await Instance().ArchiveAsync(ProposalId, cancellation);
        var written = files.WriteBytes(scan.Value(model.Output) ?? ProposalId + ".zip", archive);
        Line(Messages.Text("report.written", written));
        return ExitCode.Valid;
    }

    private async Task<int> DescribeAsync(CancellationToken cancellation)
    {
        var foundry = Instance();
        var title = scan.Value(model.Title);
        var bodyFile = scan.Value(model.BodyFile);
        var description = title is null && bodyFile is null
            ? await foundry.DescriptionAsync(ProposalId, cancellation)
            : await foundry.DescribeAsync(ProposalId, title ?? (await foundry.DescriptionAsync(ProposalId, cancellation)).Path("title").AsText(), await BodyOfAsync(bodyFile, foundry, cancellation), cancellation);
        Line(description.Path("title").AsText());
        Line(string.Empty);
        Line(description.Path("body").AsText());
        return ExitCode.Valid;
    }

    private async Task<int> PreviewAsync(CancellationToken cancellation)
    {
        var foundry = Instance();
        var preview = await foundry.PreviewAsync(ProposalId, cancellation);
        Line(Messages.Text("preview.files"));
        preview.Path("files").Elements().ToList().ForEach(file => Line(Messages.Text("preview.file", file.Path("path").AsText(), file.Path("addedLines").AsInt(0), file.Path("removedLines").AsInt(0))));
        Line(Messages.Text("preview.changes"));
        preview.Path("changes").Elements().ToList().ForEach(change => Line(Messages.Text("preview.change", change.Path("operation").AsText(), change.Path("itemName").AsText(), change.Path("reason").AsText())));
        var verdict = await foundry.ChecksAsync(ProposalId, cancellation);
        Line(Messages.Text("checks.heading"));
        verdict.Path("checks").Elements().ToList().ForEach(check => Line(Messages.Text(
            "check.line",
            Messages.Required("check." + check.Path("check").AsText()),
            Messages.Required("outcome." + (check.Path("outcome").AsText()).ToLowerInvariant()))));
        return ExitCode.Valid;
    }

    private async Task<int> DecideAsync(string decision, List<KeyValuePair<string, string>> details, CancellationToken cancellation)
    {
        var number = scan.Number(model.Item)!.Value;
        var foundry = Instance();
        var item = ItemOf(await foundry.ProposalAsync(ProposalId, cancellation), number, ProposalId);
        List<KeyValuePair<string, string>> body = [.. details, new("operation", item.Path("operation").AsText()), new("itemName", item.Path("itemName").AsText())];
        var decided = ItemOf(await foundry.DecideAsync(ProposalId, decision, body, cancellation), number, ProposalId);
        Line(ItemLine(number, decided));
        return ExitCode.Valid;
    }

    private FoundryInstance Instance()
    {
        var language = environment.Language(scan.Value(model.Language));
        Messages = MessageBundle.ForCommandLine(language);
        return instance ??= FoundryConnection.Of(environment, model, scan, language, files);
    }

    private static List<JsonTree> Items(JsonTree proposal) => [.. proposal.Path("items").Elements()];

    private static JsonTree ItemOf(JsonTree proposal, int number, string proposalId)
    {
        var items = Items(proposal);
        return number < 1 || number > items.Count ? throw new UsageRefusedException("usage.item", number, proposalId, items.Count) : items[number - 1];
    }

    private string ItemLine(int number, JsonTree item) =>
        Messages.Text("review.item", number, Messages.Required("decision." + item.Path("decision").AsText()), item.Path("operation").AsText(), item.Path("itemName").AsText(), item.Path("technique").AsText(), Score(item.Path("confidence")));

    /// <summary>The item's confidence score, marked when below the team's threshold (E4.3); a dash for an item without score or a Foundry that gives none.</summary>
    private string Score(JsonTree confidence)
    {
        if (!confidence.Path("score").IsTextual)
        {
            return "—";
        }
        var score = confidence.Path("score").AsText();
        return confidence.Path("belowThreshold").AsBoolean(false) ? Messages.Text("review.score.below", score) : score;
    }

    private string Summary(List<JsonTree> items)
    {
        var summary = Messages.Text("review.summary", Count(items, "accepted") + Count(items, "automatically_accepted"), Count(items, "rejected"), Count(items, "pending"));
        var withdrawn = Count(items, "withdrawn");
        return withdrawn == 0 ? summary : summary + Messages.Text("review.summary.withdrawn", withdrawn);
    }

    /// <summary>Where the automatic merge of the proposal's pull request stands (E4.3), once Foundry took it; nothing before, nor from a Foundry that does not tell it.</summary>
    private async Task<string?> AutomaticMergeAsync(FoundryInstance foundry, string proposalId, CancellationToken cancellation)
    {
        try
        {
            var merge = await foundry.AutomaticMergeAsync(proposalId, cancellation);
            var state = merge.Path("state").AsText("none");
            return state == "none" ? null : Messages.Required("review.merge." + state, merge.Path("address").AsText(string.Empty), merge.Path("detail").AsText(string.Empty), merge.Path("cause").AsText(string.Empty));
        }
        catch (FoundryRefusedException)
        {
            return null;
        }
    }

    private static long Count(List<JsonTree> items, string decision) => items.Count(item => decision == item.Path("decision").AsText());

    private async Task<string> BodyOfAsync(string? file, FoundryInstance foundry, CancellationToken cancellation) =>
        file is null ? (await foundry.DescriptionAsync(ProposalId, cancellation)).Path("body").AsText() : files.ReadText(file);

    private void Line(string text) => output.Write(text + "\n");
}
