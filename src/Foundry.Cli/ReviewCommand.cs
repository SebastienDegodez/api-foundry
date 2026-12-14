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

    public int Run(CancellationToken cancellation)
    {
        var command = scan.Command;
        return command == model.List ? List()
            : command == model.Accept ? Decide("accept", [])
            : command == model.Correct ? Decide("correct", [new("path", scan.Value(model.Path)!), new("value", scan.Value(model.Value)!)])
            : command == model.Reject ? Reject()
            : command == model.Approve ? Approve()
            : command == model.Download ? Download()
            : command == model.Describe ? Describe()
            : Preview();
    }

    public void Dispose() => instance?.Dispose();

    private int List()
    {
        var proposal = Instance().Proposal(ProposalId);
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
        if (AutomaticMerge(Instance(), ProposalId) is { } merge)
        {
            Line(merge);
        }
        return ExitCode.Valid;
    }

    private int Reject()
    {
        var reason = scan.Value(model.Reason)!;
        return string.IsNullOrWhiteSpace(reason) ? throw new UsageRefusedException("usage.reason") : Decide("reject", [new("reason", reason)]);
    }

    private int Approve()
    {
        var proposal = Instance().Approve(ProposalId);
        Line(Messages.Text("review.approved", proposal.Path("proposalId").AsText()));
        return ExitCode.Valid;
    }

    private int Download()
    {
        var archive = Instance().Archive(ProposalId);
        var written = files.WriteBytes(scan.Value(model.Output) ?? ProposalId + ".zip", archive);
        Line(Messages.Text("report.written", written));
        return ExitCode.Valid;
    }

    private int Describe()
    {
        var foundry = Instance();
        var title = scan.Value(model.Title);
        var bodyFile = scan.Value(model.BodyFile);
        var description = title is null && bodyFile is null
            ? foundry.Description(ProposalId)
            : foundry.Describe(ProposalId, title ?? foundry.Description(ProposalId).Path("title").AsText(), BodyOf(bodyFile, foundry));
        Line(description.Path("title").AsText());
        Line(string.Empty);
        Line(description.Path("body").AsText());
        return ExitCode.Valid;
    }

    private int Preview()
    {
        var foundry = Instance();
        var preview = foundry.Preview(ProposalId);
        Line(Messages.Text("preview.files"));
        preview.Path("files").Elements().ToList().ForEach(file => Line(Messages.Text("preview.file", file.Path("path").AsText(), file.Path("addedLines").AsInt(0), file.Path("removedLines").AsInt(0))));
        Line(Messages.Text("preview.changes"));
        preview.Path("changes").Elements().ToList().ForEach(change => Line(Messages.Text("preview.change", change.Path("operation").AsText(), change.Path("itemName").AsText(), change.Path("reason").AsText())));
        var verdict = foundry.Checks(ProposalId);
        Line(Messages.Text("checks.heading"));
        verdict.Path("checks").Elements().ToList().ForEach(check => Line(Messages.Text(
            "check.line",
            Messages.Required("check." + check.Path("check").AsText()),
            Messages.Required("outcome." + (check.Path("outcome").AsText()).ToLowerInvariant()))));
        return ExitCode.Valid;
    }

    private int Decide(string decision, List<KeyValuePair<string, string>> details)
    {
        var number = scan.Number(model.Item)!.Value;
        var foundry = Instance();
        var item = ItemOf(foundry.Proposal(ProposalId), number, ProposalId);
        List<KeyValuePair<string, string>> body = [.. details, new("operation", item.Path("operation").AsText()), new("itemName", item.Path("itemName").AsText())];
        var decided = ItemOf(foundry.Decide(ProposalId, decision, body), number, ProposalId);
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
    private string? AutomaticMerge(FoundryInstance foundry, string proposalId)
    {
        try
        {
            var merge = foundry.AutomaticMerge(proposalId);
            var state = merge.Path("state").AsText("none");
            return state == "none" ? null : Messages.Required("review.merge." + state, merge.Path("address").AsText(string.Empty), merge.Path("detail").AsText(string.Empty), merge.Path("cause").AsText(string.Empty));
        }
        catch (FoundryRefusedException)
        {
            return null;
        }
    }

    private static long Count(List<JsonTree> items, string decision) => items.Count(item => decision == item.Path("decision").AsText());

    private string BodyOf(string? file, FoundryInstance foundry) =>
        file is null ? foundry.Description(ProposalId).Path("body").AsText() : files.ReadText(file);

    private void Line(string text) => output.Write(text + "\n");
}
