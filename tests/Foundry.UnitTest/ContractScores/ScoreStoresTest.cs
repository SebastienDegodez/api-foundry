using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractScores;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ContractScores;

/// <summary>The last score of each API, in the files the replicas share and in the SQLite database of the state: both keep the same.</summary>
public sealed class ScoreStoresTest : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-scores-").FullName;
    private readonly List<string> told = [];
    private string? database;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_last_score_of_an_API_replaces_the_one_before_and_no_other(string mode)
    {
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("../claims / v1", 26)), Stop);
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("Quotes", 55)), Stop);
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("../claims / v1", 36)), Stop);

        var kept = await Store(mode).OfAsync(new ApiName("../claims / v1"), Stop);

        Assert.NotNull(kept);
        Assert.Empty(kept.Moves);
        Assert.Equal(Score("../claims / v1", 36).Origin, kept.Last.Origin);
        Assert.Equal([new CriterionPoints("described-fields", new Points(36, 55))], kept.Last.Appraisal.Score.Agents.Criteria);
        Assert.Equal((ReadinessLevel.Basic, ReadinessLevel.Best), (kept.Last.Appraisal.Score.Agents.Readiness.Level, kept.Last.Appraisal.Score.Humans.Readiness.Level));
        Assert.Equal(["encrypted-calls"], kept.Last.Appraisal.Score.Agents.Readiness.Limits);
        Assert.Empty(kept.Last.Appraisal.Score.Humans.Readiness.Limits);
        Assert.Equal([new CriterionPoints("presentation", new Points(10, 10))], kept.Last.Appraisal.Score.Humans.Criteria);
        var improvement = Assert.Single(kept.Last.Appraisal.Advice.Improvements);
        Assert.Equal(("described-fields", 8, new PointsToGain(4, 3)), (improvement.Lack.Criterion, improvement.Lack.Where.Count, improvement.Gain));
        Assert.Equal(["Claim › policyId"], improvement.Lack.Where.First);
        Assert.Equal(
            [("lighten-sends", 1, "POST /claims", new OperationLoad(new SentBody(307, 7), null)), ("write-maximum", 60, "GET /claims", new OperationLoad(null, new ReadList(490, null))), ("lower-maximum", 1, "GET /quotes", new OperationLoad(null, new ReadList(25, 1000)))],
            kept.Last.Appraisal.Advice.Overloads.Select(overload => (overload.Correction, overload.Where.Count, Assert.Single(overload.Where.First).Operation, overload.Where.First[0].Load)));
        Assert.Equal(55, (await Store(mode).OfAsync(new ApiName("Quotes"), Stop))?.Last.Appraisal.Score.Agents.Total().Earned);
        Assert.Null(await Store(mode).OfAsync(new ApiName("Unknown"), Stop));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task What_moved_is_kept_with_its_cause(string mode)
    {
        var history = ScoreHistory.StartedBy(Score("Claims", 26, ScoringGrid.Version - 1)).Then(Score("Claims", 36));
        await Store(mode).WriteAsync(history, Stop);

        var move = Assert.Single((await Store(mode).OfAsync(new ApiName("Claims"), Stop))!.Moves);

        var written = Assert.Single(history.Moves);
        Assert.Equal((written.Trace, written.Moved.Agents.Overall, written.Moved.Humans.Overall), (move.Trace, move.Moved.Agents.Overall, move.Moved.Humans.Overall));
        Assert.Equal((MoveCause.Grid, 26, 36), (move.Trace.Cause, move.Moved.Agents.Overall.From.Total.Earned, move.Moved.Agents.Overall.To.Total.Earned));
        Assert.Equal([new CriterionMove("described-fields", new PointsChange(new Points(26, 55), new Points(36, 55)))], move.Moved.Agents.Criteria);
        Assert.Empty(move.Moved.Humans.Criteria);
    }

    // A replica of the version before knows two causes: it would skip a document that names a third, and start the history again.
    [Fact]
    public async Task What_the_card_moved_is_kept_in_words_the_version_before_reads()
    {
        var before = Score("Claims", 26);
        var after = Score("Claims", 36);
        after = after with { Origin = after.Origin with { Text = after.Origin.Text with { Files = new ScoredFiles(after.Origin.Text.Print, AgentCardStanding.Valid) } } };
        await Store("file").WriteAsync(ScoreHistory.StartedBy(before).Then(after), Stop);

        var kept = await Store("file").OfAsync(new ApiName("Claims"), Stop);

        Assert.Equal((MoveCause.AgentCard, AgentCardStanding.Valid), (Assert.Single(kept!.Moves).Trace.Cause, kept.Last.Origin.Text.Card));
        var written = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(folder, "*", SearchOption.AllDirectories)), Stop);
        Assert.Contains("\"cause\":\"Contract\"", written, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_last_scores_asked_are_read_at_once_without_the_unreadable_ones(string mode)
    {
        ApiName[] asked = [new("Claims"), new("Quotes"), new("Damaged"), new("Unknown")];
        Assert.Empty(await Store(mode).LastOfAsync(asked, Stop));
        Assert.Empty(await Store(mode).LastOfAsync([], Stop));

        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("Claims", 26)), Stop);
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("Quotes", 55)), Stop);
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("Claims", 36)), Stop);
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score("Orders", 26)), Stop);
        await DamageAsync(mode, "Damaged");

        Assert.Equal([("Claims", 36), ("Quotes", 55)],
            (await Store(mode).LastOfAsync(asked, Stop)).Select(kept => (kept.Origin.Text.Api.Name.Value, kept.Appraisal.Score.Agents.Total().Earned)).Order());
        Assert.Single(told);
    }

    [Fact]
    public async Task A_document_nobody_can_read_is_told_and_counts_as_no_score()
    {
        await Store("file").WriteAsync(ScoreHistory.StartedBy(Score("Claims", 26)), Stop);
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        await File.WriteAllTextAsync(file, """{ "api": "Claims" }""", Stop);

        Assert.Null(await Store("file").OfAsync(new ApiName("Claims"), Stop));
        Assert.StartsWith("Ignored the unreadable score of a contract", Assert.Single(told), StringComparison.Ordinal);
    }

    // The grid in force scores again a contract another grid scored; a text of another version or of another print too.
    [Theory]
    [InlineData("1.0", "print", 0, true)]
    [InlineData("1.1", "print", 0, false)]
    [InlineData("1.0", "other", 0, false)]
    [InlineData("1.0", "print", 1, false)]
    public void A_score_holds_for_the_same_text_by_the_grid_in_force(string version, string print, int older, bool holds)
    {
        var kept = Score("Claims", 26, ScoringGrid.Version - older);

        Assert.Equal(holds, kept.Holds(new ScoredText(ApiIdentity.Of("Claims", version), print)));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static KeptScore Score(string api, int points, int grid = ScoringGrid.Version) => new(
        new ScoreOrigin(new ScoredText(ApiIdentity.Of(api, "1.0"), "print"), new Scoring(grid, At)),
        new ContractAppraisal(new ContractScore(
            new AudienceScore([new CriterionPoints("described-fields", new Points(points, 55))], new Readiness(new ReachedLevel(ReadinessLevel.Ready, [new("encrypted-calls", ReadinessLevel.Basic)]), null)),
            new AudienceScore([new CriterionPoints("presentation", new Points(10, 10))], new Readiness(new ReachedLevel(ReadinessLevel.Best, []), null))),
            new ContractAdvice(
                [new Improvement(new Lack("described-fields", new LackingPlaces(8, ["Claim › policyId"])), new PointsToGain(4, 3))],
                [
                    new Overload("lighten-sends", new HeavyOperations(1, [new HeavyOperation("POST /claims", new OperationLoad(new SentBody(307, 7), null))])),
                    new Overload("write-maximum", new HeavyOperations(60, [new HeavyOperation("GET /claims", new OperationLoad(null, new ReadList(490, null)))])),
                    new Overload("lower-maximum", new HeavyOperations(1, [new HeavyOperation("GET /quotes", new OperationLoad(null, new ReadList(25, 1000)))])),
                ])));

    [Theory]
    [InlineData("file")]
    [InlineData("database")]
    public async Task The_level_reached_and_the_one_kept_for_a_while_are_read_as_written(string mode)
    {
        var kept = Score("Claims", 26);
        var readiness = new Readiness(new ReachedLevel(ReadinessLevel.Ready, [new("encrypted-calls", ReadinessLevel.Basic)]), new Grace(ReadinessLevel.Best, At.AddDays(30)));
        kept = kept with { Appraisal = kept.Appraisal with { Score = kept.Appraisal.Score with { Agents = kept.Appraisal.Score.Agents with { Readiness = readiness } } } };
        await Store(mode).WriteAsync(ScoreHistory.StartedBy(kept), Stop);

        var read = (await Store(mode).OfAsync(new ApiName("Claims"), Stop))!.Last.Appraisal.Score;

        Assert.Equal((ReadinessLevel.Basic, readiness.Grace), (read.Agents.Readiness.Reached.Level, read.Agents.Readiness.Grace));
        Assert.Null(read.Humans.Readiness.Grace);
    }

    [Fact]
    public async Task A_document_written_before_the_moves_and_the_graces_were_kept_is_read_without_any()
    {
        await Store("file").WriteAsync(ScoreHistory.StartedBy(Score("Claims", 26)), Stop);
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        var written = await File.ReadAllTextAsync(file, Stop);
        await File.WriteAllTextAsync(file, written.Replace(",\"moves\":[]", "", StringComparison.Ordinal).Replace(",\"grace\":null", "", StringComparison.Ordinal), Stop);

        Assert.Empty((await Store("file").OfAsync(new ApiName("Claims"), Stop))!.Moves);
        Assert.NotEqual(written, await File.ReadAllTextAsync(file, Stop));
    }

    [Fact]
    public async Task A_document_written_before_the_alerts_were_kept_is_read_without_any()
    {
        await Store("file").WriteAsync(ScoreHistory.StartedBy(Score("Claims", 26)), Stop);
        var file = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        var document = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(file, Stop))!.AsObject();
        Assert.True(document.Remove("overloads"));
        await File.WriteAllTextAsync(file, document.ToJsonString(), Stop);

        var advice = (await Store("file").OfAsync(new ApiName("Claims"), Stop))!.Last.Appraisal.Advice;

        Assert.Empty(advice.Overloads);
        Assert.Single(advice.Improvements);
    }

    [Fact]
    public async Task A_link_in_the_folder_of_the_scores_is_told_and_hides_no_other()
    {
        await Store("file").WriteAsync(ScoreHistory.StartedBy(Score("Claims", 26)), Stop);
        var kept = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories));
        await Store("file").WriteAsync(ScoreHistory.StartedBy(Score("Quotes", 55)), Stop);
        var linked = Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories), file => file != kept);
        File.Delete(linked);
        File.CreateSymbolicLink(linked, kept);

        Assert.Single(await Store("file").LastOfAsync([new("Quotes"), new("Claims")], Stop));
        Assert.StartsWith("Ignored the score of a contract: The store refuses a link", Assert.Single(told), StringComparison.Ordinal);
    }

    /// <summary>Keeps a document nobody can read as the score of an API.</summary>
    private async Task DamageAsync(string mode, string api)
    {
        const string Unreadable = """{ "api": "Damaged" }""";
        if (mode == "file")
        {
            var before = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories);
            await Store(mode).WriteAsync(ScoreHistory.StartedBy(Score(api, 26)), Stop);
            await File.WriteAllTextAsync(Assert.Single(Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).Except(before)), Unreadable, Stop);
            return;
        }

        await using var connection = await ((Foundry.Infrastructure.Stores.IStateDatabase)new Foundry.Infrastructure.Stores.SqliteStateDatabase(database!)).OpenConnectionAsync(Stop);
        await using var command = connection.CreateCommand();
        command.CommandText = $"INSERT INTO contract_scores (api, document) VALUES ('{api}', '{Unreadable}')";
        await command.ExecuteNonQueryAsync(Stop);
    }

    private ScoreStore Store(string mode) => mode == "file"
        ? new ScoreStore(new ApiDocumentFiles(folder, ScoreStore.Folder), told.Add)
        : new ScoreStore(new ApiDocumentRows(new Foundry.Infrastructure.Stores.SqliteStateDatabase(database ??= SqliteSchema.AppliedIn(folder)), ScoreStore.Table), told.Add);
}
