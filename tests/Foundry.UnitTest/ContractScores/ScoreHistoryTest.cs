using Foundry.Application.ContractAudits;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.ContractScores.Contract;

namespace Foundry.UnitTest.ContractScores;

/// <summary>What the scenarios do not reach of the moves of a score: a grid that changed, a criterion that stops being judged, and how many moves stay.</summary>
public sealed class ScoreHistoryTest
{
    private static readonly DateTimeOffset At = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_same_text_scored_by_another_grid_moves_because_of_the_grid()
    {
        var move = Assert.Single(ScoreHistory.StartedBy(Score("print", 1, ("presentation", 5, 10))).Then(Score("print", 2, ("presentation", 5, 10), ("followed-work", 0, 5))).Moves);

        Assert.Equal((MoveCause.Grid, 2), (move.Trace.Cause, move.Trace.Origin.Scoring.GridVersion));
        Assert.Equal([new CriterionMove("followed-work", new PointsChange(Points.None, new Points(0, 5)))], move.Moved.Agents.Criteria);
    }

    // Its bonuses can no longer be counted: the contract is not blamed for them, and its status waits.
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void A_contract_that_changed_since_a_grid_with_bonuses_moves_once_because_of_the_grid(int grid)
    {
        var kept = Score("print", grid, ("described-operations", 10, 10));
        var best = kept with { Appraisal = kept.Appraisal with { Score = kept.Appraisal.Score with { Humans = Audience(95, null) } } };

        var history = ScoreHistory.StartedBy(best).Next(best.Origin.Text with { Files = new ScoredFiles("other", AgentCardStanding.None) }, Poor(), At);

        var move = Assert.Single(history.Moves);
        Assert.Equal((MoveCause.Grid, ReadinessLevel.Best), (move.Trace.Cause, history.Last.Appraisal.Score.Humans.Readiness.Level));
        Assert.Equal(At.AddDays(30), history.Last.Appraisal.Score.Humans.Readiness.Grace?.Until);
    }

    // The card was there before the grid judged it: the update brings the points, not a change of the card.
    [Fact]
    public void A_card_found_when_the_grid_starts_to_judge_it_moves_the_score_once_because_of_the_grid()
    {
        var text = new ScoredText(ApiIdentity.Of("Claims", "1.0"), "print");
        var history = ScoreHistory.StartedBy(KeptScore.Of(text, Poor(), new Scoring(ScoringGrid.Version - 1, At)));

        var move = Assert.Single(history.Next(text with { Files = new ScoredFiles("print", AgentCardStanding.Valid) }, Poor(), At).Moves);

        Assert.Equal(MoveCause.Grid, move.Trace.Cause);
        Assert.Equal([new CriterionMove("agent-card", new PointsChange(Points.None, new Points(2, 2)))], move.Moved.Agents.Criteria);
    }

    [Theory]
    [InlineData(AgentCardStanding.None, AgentCardStanding.Valid, true)]
    [InlineData(AgentCardStanding.Invalid, AgentCardStanding.Valid, true)]
    [InlineData(AgentCardStanding.None, AgentCardStanding.Invalid, false)]
    [InlineData(AgentCardStanding.Valid, AgentCardStanding.Invalid, false)]
    [InlineData(AgentCardStanding.Valid, AgentCardStanding.None, false)]
    public void A_status_kept_falls_with_what_the_card_takes_and_stays_with_what_it_brings(AgentCardStanding before, AgentCardStanding after, bool stays)
    {
        var text = new ScoredText(ApiIdentity.Of("Claims", "1.0"), new ScoredFiles("print", before));
        var kept = KeptScore.Of(text, Poor(), At);
        var agents = kept.Appraisal.Score.Agents;
        var grace = new Grace(ReadinessLevel.Best, At.AddDays(30));
        kept = kept with { Appraisal = kept.Appraisal with { Score = kept.Appraisal.Score with { Agents = agents with { Readiness = agents.Readiness with { Grace = grace } } } } };

        var history = ScoreHistory.StartedBy(kept).Next(text with { Files = new ScoredFiles("print", after) }, Poor(), At);

        Assert.Equal(stays ? grace : null, history.Last.Appraisal.Score.Agents.Readiness.Grace);
        Assert.Equal(MoveCause.AgentCard, Assert.Single(history.Moves).Trace.Cause);
    }

    [Fact]
    public void A_criterion_the_contract_gives_nothing_to_judge_for_any_more_leaves_after_those_that_moved()
    {
        var move = Assert.Single(ScoreHistory.StartedBy(Score("print", 1, ("call-limit", 5, 5), ("presentation", 5, 10))).Then(Score("other", 1, ("presentation", 10, 10))).Moves);

        Assert.Equal(MoveCause.Contract, move.Trace.Cause);
        Assert.Equal([new CriterionMove("presentation", new PointsChange(new Points(5, 10), new Points(10, 10))), new CriterionMove("call-limit", new PointsChange(new Points(5, 5), Points.None))], move.Moved.Agents.Criteria);
        Assert.Equal(new Points(10, 15), move.Moved.Agents.Overall.From.Total);
    }

    [Fact]
    public void A_status_that_changes_without_any_point_is_a_move()
    {
        var lower = Score("other", 1, ("presentation", 5, 10));
        lower = lower with { Appraisal = lower.Appraisal with { Score = lower.Appraisal.Score with { Humans = new AudienceScore([], new Readiness(new ReachedLevel(ReadinessLevel.Basic, [new("broken-reference", ReadinessLevel.NotReady)]), null)) } } };

        var move = Assert.Single(ScoreHistory.StartedBy(Score("print", 1, ("presentation", 5, 10))).Then(lower).Moves);

        Assert.Equal((ReadinessLevel.Basic, ReadinessLevel.NotReady), (move.Moved.Humans.Overall.From.Level, move.Moved.Humans.Overall.To.Level));
    }

    [Fact]
    public void The_thirty_most_recent_moves_stay_the_last_first()
    {
        var history = ScoreHistory.StartedBy(Score("0", 1, ("presentation", 0, 100)));
        for (var points = 1; points <= 31; points++)
        {
            history = history.Then(Score($"{points}", 1, ("presentation", points, 100)));
        }

        Assert.Equal(Enumerable.Range(2, 30).Reverse(), history.Moves.Select(move => move.Moved.Agents.Overall.To.Total.Earned));
        Assert.Equal("31", history.Last.Origin.Text.Print);
    }

    [Fact]
    public void Another_change_of_the_grid_does_not_extend_a_status_already_kept()
    {
        var first = Audience(80, null).ByAnotherGrid(Audience(95, null), At);
        var second = Audience(50, null).ByAnotherGrid(first, At.AddDays(10));

        Assert.Equal(new Grace(ReadinessLevel.Best, At.AddDays(30)), second.Readiness.Grace);
        Assert.Equal((ReadinessLevel.Best, 40), (second.Readiness.Level, second.Missing()));
    }

    [Fact]
    public void A_status_kept_falls_with_the_first_point_the_contract_loses_even_within_the_same_level()
    {
        var kept = Audience(80, new Grace(ReadinessLevel.Best, At));

        Assert.Equal(kept.Readiness.Grace, Audience(80, null).After(kept).Readiness.Grace);
        Assert.Equal(kept.Readiness.Grace, Audience(81, null).After(kept).Readiness.Grace);
        Assert.Null(Audience(79, null).After(kept).Readiness.Grace);
        Assert.Null(Audience(90, null).After(kept).Readiness.Grace);
    }

    [Fact]
    public void A_status_kept_falls_with_a_new_limit_of_the_contract_even_when_no_point_moves()
    {
        var kept = Audience(80, new Grace(ReadinessLevel.Best, At));

        var score = Audience(80, null, new ReadinessLimit("broken-reference", ReadinessLevel.NotReady)).After(kept);

        Assert.Equal((null, ReadinessLevel.NotReady), (score.Readiness.Grace, score.Readiness.Level));
    }

    [Fact]
    public void A_limit_under_the_status_kept_is_told_with_the_points_that_lack_though_the_points_alone_do_not_reach_it()
    {
        var idempotency = new ReadinessLimit("idempotent-creations", ReadinessLevel.Ready);

        var kept = Audience(80, null, idempotency).ByAnotherGrid(Audience(95, null), At);

        Assert.Equal((ReadinessLevel.Best, 10), (kept.Readiness.Level, kept.Missing()));
        Assert.Equal(["idempotent-creations"], kept.Readiness.Limits);
        Assert.Empty(Audience(80, null, idempotency).Readiness.Limits);
    }

    private static ContractToScore Poor() => Assert.IsType<ContractToScore>(
        new OpenApiContractReadings(new ContractExpectationsReads(ContractAuditsModule.Outlines())).Read("""
            openapi: 3.1.0
            info: { title: Claims, version: "1.0" }
            paths: { /claims: { get: { responses: { '200': {} } } } }
            """, TestContext.Current.CancellationToken));

    private static AudienceScore Audience(int earned, Grace? grace, params ReadinessLimit[] limits)
    {
        var score = AudienceScore.Of([new CriterionPoints("presentation", new Points(earned, 100))], ReadinessScale.Humans, limits);
        return score with { Readiness = score.Readiness with { Grace = grace } };
    }

    private static KeptScore Score(string print, int grid, params (string Criterion, int Earned, int Possible)[] agents) => new(
        new ScoreOrigin(new ScoredText(ApiIdentity.Of("Claims", "1.0"), print), new Scoring(grid, At)),
        new ContractAppraisal(new ContractScore(
            new AudienceScore([.. agents.Select(points => new CriterionPoints(points.Criterion, new Points(points.Earned, points.Possible)))], new Readiness(new ReachedLevel(ReadinessLevel.Basic, []), null)),
            new AudienceScore([], new Readiness(new ReachedLevel(ReadinessLevel.Basic, []), null))), new ContractAdvice([], [])));
}
