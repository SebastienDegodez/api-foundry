namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract: how well an agent can use it, and how well a human can.</summary>
public sealed record ContractScore(AudienceScore Agents, AudienceScore Humans)
{
    /// <summary>This score, by the grid of the one before it, once the contract changed.</summary>
    internal ContractScore After(ContractScore before) => new(Agents.After(before.Agents), Humans.After(before.Humans));

    /// <summary>This score of the same contract by another grid.</summary>
    internal ContractScore ByAnotherGrid(ContractScore before, DateTimeOffset at) => new(Agents.ByAnotherGrid(before.Agents, at), Humans.ByAnotherGrid(before.Humans, at));

    /// <summary>This score at this date, without a grace that is over.</summary>
    internal ContractScore At(DateTimeOffset now) => new(Agents.At(now), Humans.At(now));

    /// <summary>Whether the status for one of them waits for this criterion.</summary>
    internal bool WaitsFor(string criterion) => Agents.WaitsFor(criterion) || Humans.WaitsFor(criterion);
}
