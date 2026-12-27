using Foundry.Domain.ContractScores.Grid;

namespace Foundry.Domain.ContractScores;

/// <summary>What is to score: the text of a contract, by this version of the grid.</summary>
public sealed record ScoringSubject(ScoredText Text, int GridVersion)
{
    /// <summary>This contract, by the grid in force.</summary>
    internal static ScoringSubject Of(ScoredText contract) => new(contract, ScoringGrid.Version);

    /// <summary>Whether scoring this contract is the same work: by the grid in force, or by a later one, which is another replica's while the instance is updated.</summary>
    internal bool Covers(ScoredText contract) => Text == contract && GridVersion >= ScoringGrid.Version;
}
