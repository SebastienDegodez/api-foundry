using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Domain.ContractScores;

/// <summary>Why the score of an API moved: its contract changed, the grid did, or the card of its agent.</summary>
public enum MoveCause
{
    Contract,
    Grid,
    AgentCard,
}

/// <summary>A rise or a fall of the score of an API: the score it led to, with its one cause, and what moved for each audience.</summary>
public sealed record ScoreMove(MoveTrace Trace, MovedScore Moved)
{
    /// <summary>What moved between these two scores; none when a contract changed without moving a point.</summary>
    internal static ScoreMove? Between(KeptScore before, KeptScore after)
    {
        var moved = new MovedScore(
            AudienceMove.Between(before.Appraisal.Score.Agents, after.Appraisal.Score.Agents),
            AudienceMove.Between(before.Appraisal.Score.Humans, after.Appraisal.Score.Humans));
        return moved.IsNothing() ? null : new ScoreMove(new MoveTrace(after.Origin, CauseOf(before.Origin, after.Origin)), moved);
    }

    /// <summary>The grid once it changed, whatever the text: a contract is only compared with itself by one grid.</summary>
    private static MoveCause CauseOf(ScoreOrigin before, ScoreOrigin after) =>
        before.Text == after.Text || before.Scoring.GridVersion != after.Scoring.GridVersion ? MoveCause.Grid : CauseOf(before.Text, after.Text);

    /// <summary>The card once the contract is the same one.</summary>
    private static MoveCause CauseOf(ScoredText before, ScoredText after) =>
        before.Beside(after.Card) == after ? MoveCause.AgentCard : MoveCause.Contract;
}

/// <summary>Where a move comes from: the contract and the grid of the score it led to, and its cause.</summary>
public sealed record MoveTrace(ScoreOrigin Origin, MoveCause Cause);

/// <summary>What moved for the agents, and for the humans.</summary>
public sealed record MovedScore(AudienceMove Agents, AudienceMove Humans)
{
    internal bool IsNothing() => Agents.IsNothing() && Humans.IsNothing();
}

/// <summary>What moved for one audience: its total and its status, and the criteria whose points changed, in the order of the grid.</summary>
public sealed record AudienceMove(StandingChange Overall, IReadOnlyList<CriterionMove> Criteria)
{
    internal static AudienceMove Between(AudienceScore before, AudienceScore after) => new(
        new StandingChange(Standing.Of(before), Standing.Of(after)),
        [
            .. after.Criteria.Select(points => points.Criterion).Union(before.Criteria.Select(points => points.Criterion))
                .Select(criterion => new CriterionMove(criterion, new PointsChange(before.On(criterion), after.On(criterion))))
                .Where(move => move.Points.From != move.Points.To),
        ]);

    internal bool IsNothing() => Criteria.Count == 0 && Overall.From == Overall.To;
}

/// <summary>The total and the status of an audience, before and after.</summary>
public sealed record StandingChange(Standing From, Standing To);

/// <summary>Where a contract stands for an audience: its points and its level.</summary>
public sealed record Standing(Points Total, ReadinessLevel Level)
{
    internal static Standing Of(AudienceScore score) => new(score.Total(), score.Readiness.Level);
}

/// <summary>A criterion, named by its code, whose points changed.</summary>
public sealed record CriterionMove(string Criterion, PointsChange Points);

/// <summary>Points before and after; none possible on the side where the contract had nothing to judge.</summary>
public sealed record PointsChange(Points From, Points To);
