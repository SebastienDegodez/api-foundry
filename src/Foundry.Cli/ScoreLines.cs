using Foundry.Application.ContractScores;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The points of a contract as lines (#1007): a total and a status for each audience, what keeps a status lower, then each
/// correction with the points it brings and the first places to correct, what brings the most first; and, apart, what is too heavy for an agent. The criteria and the statuses are named in
/// the words of the page of an API (<paramref name="page"/>). The places come from the contract: <see cref="TerminalText"/>.
/// </summary>
internal sealed class ScoreLines(MessageBundle messages, MessageBundle page)
{
    /// <summary>How many places of a correction are shown; the document has more.</summary>
    private const int Shown = 5;

    public IEnumerable<string> Of(ContractAppraisalViewModel score) =>
    [
        Total("score.agents", score.Agents),
        Total("score.humans", score.Humans),
        .. score.Agents.Limits.Union(score.Humans.Limits).Select(limit => page.Text("ui.score.limit." + limit)),
        .. score.Improvements.Count == 0 ? [] : score.Improvements.SelectMany(Correction).Prepend(messages.Text("score.toCorrect")),
        .. score.Overloads.Count == 0 ? [] : score.Overloads.SelectMany(Lightening).Prepend(page.Text("ui.score.load") + ". " + page.Text("ui.score.load.note")),
    ];

    private string Total(string audience, AudienceScoreViewModel score) =>
        messages.Text(audience, score.Earned, score.Possible, score.Percent, page.Text("ui.score.status." + score.Status));

    private IEnumerable<string> Correction(ImprovementViewModel improvement)
    {
        yield return "  " + page.Text($"ui.score.improve.{improvement.Criterion}.{(improvement.Count == 1 ? "one" : "many")}", improvement.Count) + " (" + Gain(improvement) + ")";
        foreach (var place in improvement.Places.Take(Shown))
        {
            yield return "    " + TerminalText.Of(place);
        }

        if (improvement.Places.Count > 0 && improvement.Count > Shown)
        {
            yield return "    " + messages.Text("score.more", improvement.Count - Shown);
        }
    }

    private IEnumerable<string> Lightening(OverloadViewModel overload)
    {
        yield return "  " + page.Text("ui.score.load." + overload.Correction) + " (" + Counted("operations", overload.Count) + ")";
        foreach (var heavy in overload.Operations.Take(Shown))
        {
            yield return "    " + TerminalText.Of(heavy.Operation);
            yield return "      " + Weight(heavy);
        }

        if (overload.Count > Shown)
        {
            yield return "    " + messages.Text("score.more", overload.Count - Shown);
        }
    }

    private string Weight(HeavyOperationViewModel heavy) => heavy switch
    {
        { Sent: { } sent } => Counted("fields", sent.Fields) + ", " + Counted("levels", sent.Levels),
        { Received: { SuggestedMaximum: { } suggested } list } => page.Text("ui.score.load.row." + (list.RowTokens == 1 ? "one" : "many"), list.RowTokens, list.TooManyRows) + " " + (list.Maximum is { } most
            ? page.Text("ui.score.load.fix.lower-maximum", most, suggested)
            : page.Text("ui.score.load.fix.write-maximum", suggested)),
        { Received: { } list } => page.Text("ui.score.load.row.alone", list.RowTokens) + " " + page.Text("ui.score.load.fix.alone" + (list.Maximum is null ? string.Empty : "Bounded")),
        _ => string.Empty,
    };

    private string Counted(string unit, int count) => page.Text($"ui.score.load.{unit}.{(count == 1 ? "one" : "many")}", count);

    private string Gain(ImprovementViewModel improvement) => string.Join(", ",
        new[] { ("score.gain.agents", improvement.Agents), ("score.gain.humans", improvement.Humans) }.Where(gain => gain.Item2 > 0).Select(gain => messages.Text(gain.Item1, gain.Item2)));
}
