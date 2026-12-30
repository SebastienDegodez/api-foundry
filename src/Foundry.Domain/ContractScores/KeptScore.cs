using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ContractScores;

/// <summary>What is judged of an API: the text of its contract, and the card of its agent beside it.</summary>
public sealed record ScoredText(ApiIdentity Api, ScoredFiles Files)
{
    /// <summary>The contract of an API no agent serves.</summary>
    public ScoredText(ApiIdentity api, string print)
        : this(api, new ScoredFiles(print, AgentCardStanding.None))
    {
    }

    public string Print => Files.Print;

    public AgentCardStanding Card => Files.Card;

    /// <summary>The contract of an API whose text is not kept yet: another one than any that is.</summary>
    public static ScoredText Awaited(ApiIdentity api) => new(api, string.Empty);

    /// <summary>The same contract, beside a card in this state.</summary>
    internal ScoredText Beside(AgentCardStanding card) => this with { Files = Files with { Card = card } };
}

/// <summary>The files a score judges: the contract, named by the print of its text (two texts of the same print are the same contract), and the state of the card of the agent.</summary>
public sealed record ScoredFiles(string Print, AgentCardStanding Card);

/// <summary>How a score was made: with this version of the grid, at this date.</summary>
public sealed record Scoring(int GridVersion, DateTimeOffset At);

/// <summary>What a score was made from: the text of a contract, and how it was scored.</summary>
public sealed record ScoreOrigin(ScoredText Text, Scoring Scoring);

/// <summary>
/// The last score of the contract of an API, kept with what it was made from: it stays until its contract or the grid
/// changes, and when a later contract cannot be read.
/// </summary>
public sealed record KeptScore(ScoreOrigin Origin, ContractAppraisal Appraisal)
{
    /// <summary>The score of this contract by the grid in force.</summary>
    public static KeptScore Of(ScoredText text, ContractToScore contract, DateTimeOffset at) => Of(text, contract, new Scoring(ScoringGrid.Version, at));

    /// <summary>The score of this contract as this version of the grid made it.</summary>
    public static KeptScore Of(ScoredText text, ContractToScore contract, Scoring scoring) =>
        new(new ScoreOrigin(text, scoring), ScoringGrid.Appraise(contract.Beside(text.Card), scoring.GridVersion));

    /// <summary>What an agent lacks in this contract, what counts the most for it first, but what these rules, found by the audit of the same contract, already tell.</summary>
    public IReadOnlyList<Lack> LackedByAgents(IReadOnlySet<string> auditRules) =>
    [
        .. Appraisal.Advice.Improvements.Where(improvement => improvement.Gain.Agents > 0)
            .OrderByDescending(improvement => improvement.Gain.Agents)
            .Select(improvement => improvement.Lack)
            .Where(lack => !AuditedCriteria.Tell(lack.Criterion, auditRules)),
    ];

    /// <summary>The same points with another status, at this date.</summary>
    internal KeptScore With(ContractScore score, DateTimeOffset at) =>
        new(Origin with { Scoring = Origin.Scoring with { At = at } }, Appraisal with { Score = score });

    /// <summary>Whether it is still the score of this text: the same contract of the same version, beside a card in the same state, by the grid in force.</summary>
    public bool Holds(ScoredText text) => Origin.Text == text && Origin.Scoring.GridVersion == ScoringGrid.Version;
}
