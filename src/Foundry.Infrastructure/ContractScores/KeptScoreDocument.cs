using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The JSON document of the last score of an API, the same in a file and in a row of a database: the API and the version scored,
/// the print of its contract, the state of the card of its agent, the version of the grid, the date in ISO-8601, UTC, and, for each audience, its status and its points on each criterion, then what to
/// improve, and why the points moved and what is too heavy for an agent (each absent from a document written before it was kept); of the contract, only the names of the first places to improve, never a description nor an example.
/// </summary>
internal sealed record KeptScoreDocument(string Api, string Version, string Print, int Grid, string ScoredAt, StoredAudience Agents, StoredAudience Humans, List<StoredImprovement> Improvements, List<StoredMove>? Moves = null, List<StoredOverload>? Overloads = null, AgentCardStanding Card = AgentCardStanding.None)
{
    internal static string TextOf(ScoreHistory history) => JsonSerializer.Serialize(Of(history), KeptScoreJson.Default.KeptScoreDocument);

    /// <summary>The score a document holds; none, told to <paramref name="skipped"/>, when it cannot be read: the next pass writes it again.</summary>
    internal static ScoreHistory? Read(string document, Action<string> skipped) => StoredRows.ReadOrSkip(
        document, text => JsonSerializer.Deserialize(text, KeptScoreJson.Default.KeptScoreDocument)?.History(), skipped, "Ignored the unreadable score of a contract: ");

    private static KeptScoreDocument Of(ScoreHistory history)
    {
        var kept = history.Last;
        var (text, scoring) = (kept.Origin.Text, kept.Origin.Scoring);
        return new(text.Api.Name.Value, text.Api.Version.Value, text.Print, scoring.GridVersion, StoreFiles.InstantText(scoring.At),
            StoredAudience.Of(kept.Appraisal.Score.Agents), StoredAudience.Of(kept.Appraisal.Score.Humans), [.. kept.Appraisal.Advice.Improvements.Select(StoredImprovement.Of)],
            [.. history.Moves.Select(StoredMove.Of)],
            [.. kept.Appraisal.Advice.Overloads.Select(StoredOverload.Of)],
            text.Card);
    }

    private ScoreHistory History() => new(Score(), [.. (Moves ?? []).Select(move => move.Move(new ApiName(Api)))]);

    private KeptScore Score() => new(
        new ScoreOrigin(new ScoredText(ApiIdentity.Of(Api, Version), new ScoredFiles(Print, Card)), new Scoring(Grid, StoreFiles.Instant(ScoredAt))),
        new ContractAppraisal(new ContractScore(Agents.Score(ReadinessScale.Agents), Humans.Score(ReadinessScale.Humans)), new ContractAdvice(
            [.. Improvements.Select(improvement => improvement.Improvement())], [.. (Overloads ?? []).Select(overload => overload.Overload())])));
}

/// <summary>The score for an audience: the level its points give, the limits it meets, and its points on each criterion.</summary>
internal sealed record StoredAudience(ReadinessLevel Level, List<StoredLimit> Limits, List<StoredCriterion> Criteria, StoredGrace? Grace = null)
{
    internal static StoredAudience Of(AudienceScore score) => new(
        score.Readiness.Reached.Given,
        [.. score.Readiness.Reached.Met.Select(limit => new StoredLimit(limit.Reason, limit.Highest))],
        [.. score.Criteria.Select(points => new StoredCriterion(points.Criterion, points.Points.Earned, points.Points.Possible))],
        score.Readiness.Grace is { } grace ? new StoredGrace(grace.Level, StoreFiles.InstantText(grace.Until)) : null);

    /// <summary>The score it holds, without what an older grid gave out of the points to earn: that total could no longer be told; its
    /// status on the scale of the audience today.</summary>
    internal AudienceScore Score(ReadinessScale scale) => new(
        [.. Criteria.Where(criterion => criterion.Possible > 0).Select(criterion => new CriterionPoints(criterion.Criterion, new Points(criterion.Earned, criterion.Possible)))],
        new Readiness(new ReachedLevel(Level, [.. Limits.Select(limit => new ReadinessLimit(limit.Reason, limit.Highest))]), Grace is null ? null : new Grace(Grace.Level, StoreFiles.Instant(Grace.Until))).On(scale));
}

/// <summary>A limit the contract meets: its reason, a code, and the best level it allows.</summary>
internal sealed record StoredLimit(string Reason, ReadinessLevel Highest);

/// <summary>The level kept since the grid changed, and until when.</summary>
internal sealed record StoredGrace(ReadinessLevel Level, string Until);

/// <summary>The points of a criterion, named by its code.</summary>
internal sealed record StoredCriterion(string Criterion, int Earned, int Possible);

/// <summary>What to improve on a criterion: the points it brings, at how many places, and the first of them.</summary>
internal sealed record StoredImprovement(string Criterion, int Agents, int Humans, int Count, List<string> Places)
{
    internal static StoredImprovement Of(Improvement improvement) => new(
        improvement.Lack.Criterion, improvement.Gain.Agents, improvement.Gain.Humans, improvement.Lack.Where.Count, [.. improvement.Lack.Where.First]);

    internal Improvement Improvement() => new(new Lack(Criterion, new LackingPlaces(Count, Places)), new PointsToGain(Agents, Humans));
}

/// <summary>What is too heavy for an agent, by its correction: how many operations, and the first of them.</summary>
internal sealed record StoredOverload(string Correction, int Count, List<StoredHeavyOperation> Operations)
{
    internal static StoredOverload Of(Overload overload) => new(overload.Correction, overload.Where.Count, [.. overload.Where.First.Select(StoredHeavyOperation.Of)]);

    internal Overload Overload() => new(Correction, new HeavyOperations(Count, [.. Operations.Select(operation => operation.Operation())]));
}

/// <summary>An operation, and what it makes an agent write or read.</summary>
internal sealed record StoredHeavyOperation(string Name, StoredSentBody? Sent, StoredReadList? Read)
{
    internal static StoredHeavyOperation Of(HeavyOperation heavy) => new(
        heavy.Operation,
        heavy.Load.Sent is { } sent ? new StoredSentBody(sent.Fields, sent.Levels) : null,
        heavy.Load.Read is { } read ? new StoredReadList(read.RowTokens, read.Maximum) : null);

    internal HeavyOperation Operation() => new(Name, new OperationLoad(
        Sent is null ? null : new SentBody(Sent.Fields, Sent.Levels),
        Read is null ? null : new ReadList(Read.RowTokens, Read.Maximum)));
}

/// <summary>The fields and the levels of a request.</summary>
internal sealed record StoredSentBody(int Fields, int Levels);

/// <summary>The tokens of a row of a list, and the maximum the contract writes.</summary>
internal sealed record StoredReadList(int RowTokens, int? Maximum);

/// <summary>
/// A move of the score: the version and the print of the contract it led to, the state of the card of its agent, the version of the grid, the date, the cause, and
/// what moved for each audience. A move the card caused is written as one of the contract, with <paramref name="ByCard"/>: a replica that does not know this
/// cause yet, during an update or after a rollback, still reads the history instead of starting it again.
/// </summary>
internal sealed record StoredMove(string Version, string Print, int Grid, string At, MoveCause Cause, StoredAudienceMove Agents, StoredAudienceMove Humans, AgentCardStanding Card = AgentCardStanding.None, bool ByCard = false)
{
    internal static StoredMove Of(ScoreMove move)
    {
        var (text, scoring) = (move.Trace.Origin.Text, move.Trace.Origin.Scoring);
        var byCard = move.Trace.Cause == MoveCause.AgentCard;
        return new(text.Api.Version.Value, text.Print, scoring.GridVersion, StoreFiles.InstantText(scoring.At), byCard ? MoveCause.Contract : move.Trace.Cause,
            StoredAudienceMove.Of(move.Moved.Agents), StoredAudienceMove.Of(move.Moved.Humans), text.Card, byCard);
    }

    internal ScoreMove Move(ApiName api) => new(
        new MoveTrace(new ScoreOrigin(new ScoredText(new ApiIdentity(api, new ApiVersion(Version)), new ScoredFiles(Print, Card)), new Scoring(Grid, StoreFiles.Instant(At))), ByCard ? MoveCause.AgentCard : Cause),
        new MovedScore(Agents.Move(ReadinessScale.Agents), Humans.Move(ReadinessScale.Humans)));
}

/// <summary>What moved for an audience: its total and its level before and after, and each criterion whose points changed.</summary>
internal sealed record StoredAudienceMove(StoredStanding From, StoredStanding To, List<StoredCriterionMove> Criteria)
{
    internal static StoredAudienceMove Of(AudienceMove move) => new(
        StoredStanding.Of(move.Overall.From), StoredStanding.Of(move.Overall.To), [.. move.Criteria.Select(StoredCriterionMove.Of)]);

    internal AudienceMove Move(ReadinessScale scale) => new(new StandingChange(From.Standing(scale), To.Standing(scale)), [.. Criteria.Select(criterion => criterion.Move())]);
}

/// <summary>A total and its level.</summary>
internal sealed record StoredStanding(int Earned, int Possible, ReadinessLevel Level)
{
    internal static StoredStanding Of(Standing standing) => new(standing.Total.Earned, standing.Total.Possible, standing.Level);

    internal Standing Standing(ReadinessScale scale) => new(new Points(Earned, Possible), scale.Nearest(Level));
}

/// <summary>The points of a criterion, before and after.</summary>
internal sealed record StoredCriterionMove(string Criterion, int FromEarned, int FromPossible, int ToEarned, int ToPossible)
{
    internal static StoredCriterionMove Of(CriterionMove move) =>
        new(move.Criterion, move.Points.From.Earned, move.Points.From.Possible, move.Points.To.Earned, move.Points.To.Possible);

    internal CriterionMove Move() => new(Criterion, new PointsChange(new Points(FromEarned, FromPossible), new Points(ToEarned, ToPossible)));
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(KeptScoreDocument))]
internal sealed partial class KeptScoreJson : JsonSerializerContext;
