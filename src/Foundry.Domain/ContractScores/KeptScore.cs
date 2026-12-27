using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.ContractScores;

/// <summary>The text of the contract of an API, named by its print: two texts of the same print are the same contract.</summary>
public sealed record ScoredText(ApiIdentity Api, string Print);

/// <summary>A text as it was read in Microcks, at this date.</summary>
public sealed record ReadText(ScoredText Text, DateTimeOffset ReadAt);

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
        new(new ScoreOrigin(text, scoring), ScoringGrid.Appraise(contract, scoring.GridVersion));

    /// <summary>The same points with another status, at this date.</summary>
    internal KeptScore With(ContractScore score, DateTimeOffset at) =>
        new(Origin with { Scoring = Origin.Scoring with { At = at } }, Appraisal with { Score = score });

    /// <summary>Whether it is still the score of this text: the same contract of the same version, by the grid in force.</summary>
    public bool Holds(ScoredText text) => Origin.Text == text && Origin.Scoring.GridVersion == ScoringGrid.Version;

    /// <summary>
    /// Whether scoring this contract would go back in time: the score was made of another one read after it, or by a grid this
    /// Foundry does not know yet, as another replica does while the instance is updated.
    /// </summary>
    internal bool Outdates(ReadText contract) =>
        Origin.Scoring.GridVersion > ScoringGrid.Version || (Origin.Text != contract.Text && contract.ReadAt < Origin.Scoring.At);
}
