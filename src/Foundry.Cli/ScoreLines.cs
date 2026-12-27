using Foundry.Application.ContractScores;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// The points of a contract as lines (#1007): a total and a status for each audience, what keeps a status lower, then each
/// correction with the points it brings and the first places to correct, what brings the most first. The criteria and the statuses are named in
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

    private string Gain(ImprovementViewModel improvement) => string.Join(", ",
        new[] { ("score.gain.agents", improvement.Agents), ("score.gain.humans", improvement.Humans) }.Where(gain => gain.Item2 > 0).Select(gain => messages.Text(gain.Item1, gain.Item2)));
}
