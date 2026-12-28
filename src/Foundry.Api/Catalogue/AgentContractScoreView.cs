using Foundry.Application.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The score of an API for an agent, the one the person who connected it reads, and its codes put in words, the same words as
/// on the page; whether it is the one of the last contract; and, apart, what Foundry and Microcks add to it. Each is none when there is none to read, all of them for an API the person does not see.
/// </summary>
internal sealed record AgentContractScoreView(ContractScoreViewModel? Score, ScoringViewModel? Scoring, ExplainedScoreView? Explained, ContributionViewModel? Contribution)
{
    /// <summary>What there is to read of an API nobody named, or that the person does not see.</summary>
    public static AgentContractScoreView Nothing { get; } = new(null, null, null, null);

    public static AgentContractScoreView Of(ContractScoreViewModel? score, ScoringViewModel? scoring, ContributionViewModel? contribution, Language language) =>
        new(score, scoring, score is null ? null : ExplainedScoreView.Of(score, MessageBundle.For(language)), contribution);
}

/// <summary>The points of a contract an agent holds and that is not imported, and its codes put in words.</summary>
internal sealed record AgentContractAppraisalView(ContractAppraisalViewModel Score, ExplainedScoreView Explained)
{
    public static AgentContractAppraisalView Of(ContractAppraisalViewModel score, Language language) => new(score, ExplainedScoreView.Of(score, MessageBundle.For(language)));
}

/// <summary>What an agent gives to have a contract scored before it is imported: its text, in YAML or JSON.</summary>
internal sealed record AgentContractBody(string? Contract);

/// <summary>What keeps the status lower and, for the owner team alone, each criterion and what is too heavy for an agent.</summary>
internal sealed record ExplainedScoreView(IReadOnlyList<ExplainedLimitView> Limits, IReadOnlyList<ExplainedCriterionView>? Criteria, IReadOnlyList<ExplainedOverloadView>? Overloads)
{
    internal static ExplainedScoreView Of(ContractScoreViewModel score, MessageBundle words) => new(
        LimitsOf([score.Agents, score.Humans], words),
        score.Improvements is { } improvements
            ? CriteriaOf(improvements, [.. CountedIn([score.Agents, score.Humans]), .. score.Moves.SelectMany(move => (move.Agents.Criteria ?? []).Concat(move.Humans.Criteria ?? [])).Select(move => move.Criterion)], words)
            : null,
        OverloadsOf(score.Overloads, words));

    /// <summary>The same for a contract that is not imported, whoever holds it.</summary>
    internal static ExplainedScoreView Of(ContractAppraisalViewModel score, MessageBundle words) =>
        new(LimitsOf([score.Agents, score.Humans], words), CriteriaOf(score.Improvements, CountedIn([score.Agents, score.Humans]), words), OverloadsOf(score.Overloads, words));

    private static IReadOnlyList<ExplainedLimitView> LimitsOf(IEnumerable<AudienceScoreViewModel> audiences, MessageBundle words) =>
        [.. audiences.SelectMany(audience => audience.Limits).Distinct(StringComparer.Ordinal).Select(limit => new ExplainedLimitView(limit, words.Text("ui.score.limit." + limit)))];

    /// <summary>The corrections of what is too heavy; one the words do not know, kept by a more recent Foundry, is left out.</summary>
    private static IReadOnlyList<ExplainedOverloadView>? OverloadsOf(IReadOnlyList<OverloadViewModel>? overloads, MessageBundle words) => overloads is null ? null :
        [.. overloads.Select(overload => overload.Correction).Where(correction => words.Has("ui.score.load." + correction))
            .Select(correction => new ExplainedOverloadView(correction, words.Text("ui.score.load." + correction), words.Text("ui.score.load.why." + correction)))];

    private static IEnumerable<string> CountedIn(IEnumerable<AudienceScoreViewModel> audiences) =>
        audiences.SelectMany(audience => audience.Criteria ?? []).Select(points => points.Criterion);

    /// <summary>
    /// The criteria to correct first, what brings the most at the top, then the others counted, then those that only moved. One the
    /// words do not know, kept by a more recent Foundry, is left out.
    /// </summary>
    private static IReadOnlyList<ExplainedCriterionView> CriteriaOf(IReadOnlyList<ImprovementViewModel> improvements, IEnumerable<string> others, MessageBundle words)
    {
        var toDo = improvements.ToDictionary(improvement => improvement.Criterion, improvement => improvement.Count, StringComparer.Ordinal);
        return [.. toDo.Keys.Union(others, StringComparer.Ordinal).Where(criterion => words.Has("ui.score.criterion." + criterion))
            .Select(criterion => ExplainedCriterionView.Of(criterion, toDo.GetValueOrDefault(criterion), words))];
    }
}

/// <summary>What keeps the status under the one its points give, in a sentence.</summary>
internal sealed record ExplainedLimitView(string Limit, string Text);

/// <summary>How to lighten what is too heavy for an agent: what to do, then why and how; it brings no point.</summary>
internal sealed record ExplainedOverloadView(string Correction, string ToDo, string Why);

/// <summary>
/// The name of a criterion and why it counts, how it is proven (<c>Measured by a study</c>) and the address of the source, none for a
/// criterion that rests on a usage; and how to earn its points: what to do, what the grid checks to give them all, and a
/// piece of contract that earns them (<see cref="CorrectionExamples"/>), each none when nothing is left to gain there.
/// </summary>
internal sealed record ExplainedCriterionView(string Criterion, string Name, string Why, string Proof, string? Source, string? ToDo)
{
    /// <summary>What the grid checks to give every point; none when nothing is left to gain there.</summary>
    public string? Expected { get; init; }

    /// <summary>A piece of contract that earns them; none when nothing is left to gain there.</summary>
    public string? Example { get; init; }

    /// <summary>The words of a criterion, that lacks something at this many places.</summary>
    internal static ExplainedCriterionView Of(string criterion, int lacking, MessageBundle words)
    {
        var told = new ExplainedCriterionView(criterion, words.Text("ui.score.criterion." + criterion), words.Text("ui.score.why." + criterion),
            words.Text("ui.score.proof." + criterion), words.Has("ui.score.source." + criterion) ? words.Text("ui.score.source." + criterion) : null, null);
        var places = lacking == 1 ? "one" : "many";
        return lacking == 0 ? told : told with
        {
            ToDo = words.Text($"ui.score.improve.{criterion}.{places}", lacking),
            Expected = words.Text("ui.score.expected." + criterion),
            Example = CorrectionExamples.Of(criterion),
        };
    }
}
