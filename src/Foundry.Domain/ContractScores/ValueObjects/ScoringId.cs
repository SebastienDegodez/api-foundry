namespace Foundry.Domain.ContractScores;

/// <summary>The identity of one restart of a scoring asked by a person, so that the command carries an identifier and its log line names it.</summary>
public sealed record ScoringId(Guid Value)
{
    public static ScoringId New() => new(Guid.NewGuid());
}
