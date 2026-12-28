using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.Stores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The levels each audience tells apart: four for the agents, five for the humans, and what was kept when the agents still had five.</summary>
public sealed class ReadinessScaleTest : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-scale-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData(39, ReadinessLevel.NotReady, ReadinessLevel.NotReady)]
    [InlineData(40, ReadinessLevel.Basic, ReadinessLevel.Basic)]
    [InlineData(59, ReadinessLevel.Basic, ReadinessLevel.Basic)]
    [InlineData(60, ReadinessLevel.Basic, ReadinessLevel.AlmostReady)]
    [InlineData(74, ReadinessLevel.Basic, ReadinessLevel.AlmostReady)]
    [InlineData(75, ReadinessLevel.Ready, ReadinessLevel.Ready)]
    [InlineData(89, ReadinessLevel.Ready, ReadinessLevel.Ready)]
    [InlineData(90, ReadinessLevel.Best, ReadinessLevel.Best)]
    public void The_same_points_give_a_level_on_the_scale_of_each_audience(int percent, ReadinessLevel agents, ReadinessLevel humans) =>
        Assert.Equal((agents, humans), (Of(percent, ReadinessScale.Agents), Of(percent, ReadinessScale.Humans)));

    [Fact]
    public async Task A_level_the_agents_no_longer_have_is_read_as_the_one_under_it_and_the_humans_keep_theirs()
    {
        var kept = (await ReadAgain(new Readiness(new ReachedLevel(ReadinessLevel.AlmostReady, []), null))).Last.Appraisal.Score;

        Assert.Equal((ReadinessLevel.Basic, ReadinessLevel.AlmostReady), (kept.Agents.Readiness.Level, kept.Humans.Readiness.Level));
    }

    [Fact]
    public async Task A_move_kept_with_a_level_the_agents_no_longer_have_is_read_with_the_one_under_it()
    {
        var move = Assert.Single((await ReadAgain(new Readiness(new ReachedLevel(ReadinessLevel.AlmostReady, []), null))).Moves).Moved;

        Assert.Equal((ReadinessLevel.Basic, ReadinessLevel.AlmostReady), (move.Agents.Overall.To.Level, move.Humans.Overall.To.Level));
    }

    [Fact]
    public async Task A_move_that_starts_from_a_level_the_agents_no_longer_have_is_read_from_the_one_under_it()
    {
        var level = new Readiness(new ReachedLevel(ReadinessLevel.AlmostReady, []), null);

        var move = Assert.Single((await ReadAgain(new Readiness(new ReachedLevel(ReadinessLevel.Best, []), null), from: level)).Moves).Moved;

        Assert.Equal((ReadinessLevel.Basic, ReadinessLevel.AlmostReady), (move.Agents.Overall.From.Level, move.Humans.Overall.From.Level));
    }

    [Fact]
    public async Task A_status_kept_for_a_while_that_is_no_longer_above_the_one_reached_is_not_to_confirm_any_more()
    {
        var kept = (await ReadAgain(new Readiness(new ReachedLevel(ReadinessLevel.Basic, []), new Grace(ReadinessLevel.AlmostReady, At)))).Last.Appraisal.Score;

        Assert.Null(kept.Agents.Readiness.Grace);
        Assert.Equal(new Grace(ReadinessLevel.AlmostReady, At), kept.Humans.Readiness.Grace);
    }

    [Fact]
    public async Task A_status_kept_for_a_while_above_the_one_reached_takes_the_level_the_agents_have_and_its_end()
    {
        var kept = (await ReadAgain(new Readiness(new ReachedLevel(ReadinessLevel.NotReady, []), new Grace(ReadinessLevel.AlmostReady, At)))).Last.Appraisal.Score;

        Assert.Equal(new Grace(ReadinessLevel.Basic, At), kept.Agents.Readiness.Grace);
    }

    private static ReadinessLevel Of(int percent, ReadinessScale scale) =>
        AudienceScore.Of([new CriterionPoints("described-fields", new Points(percent, 100))], scale, []).Readiness.Level;

    /// <summary>The history of an API whose two audiences moved to this readiness, from « not ready » unless told, written then read again.</summary>
    private async Task<ScoreHistory> ReadAgain(Readiness readiness, Readiness? from = null)
    {
        var stop = TestContext.Current.CancellationToken;
        var store = new ScoreStore(new ApiDocumentFiles(folder, ScoreStore.Folder), _ => { });
        await store.WriteAsync(ScoreHistory.StartedBy(Score("first", 10, from ?? new Readiness(new ReachedLevel(ReadinessLevel.NotReady, []), null))).Then(Score("second", 20, readiness)), stop);
        return Assert.IsType<ScoreHistory>(await store.OfAsync(new ApiName("Claims"), stop));
    }

    private static KeptScore Score(string print, int points, Readiness readiness)
    {
        var audience = new AudienceScore([new CriterionPoints("described-fields", new Points(points, 100))], readiness);
        return new KeptScore(
            new ScoreOrigin(new ScoredText(ApiIdentity.Of("Claims", "1.0"), print), new Scoring(ScoringGrid.Version, At)),
            new ContractAppraisal(new ContractScore(audience, audience), new ContractAdvice([], [])));
    }
}
