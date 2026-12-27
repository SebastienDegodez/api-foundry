namespace Foundry.Domain.ContractScores;

/// <summary>The score of a contract: how well an agent can use it, and how well a human can.</summary>
public sealed record ContractScore(AudienceScore Agents, AudienceScore Humans)
{
    /// <summary>Whether the status for one of them waits for this criterion.</summary>
    internal bool WaitsFor(string criterion) => Agents.WaitsFor(criterion) || Humans.WaitsFor(criterion);
}
