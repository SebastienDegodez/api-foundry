using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>What the contracts of a team space lack for an agent, by the name of the API, then what matters the most first.</summary>
public sealed record AgentFindingsViewModel(IReadOnlyList<AgentFindingViewModel> Findings);

/// <summary>
/// A criterion of the grid, named by its code (<c>permitted-values</c>), that a contract does not meet in full for the agents: at how many places something
/// lacks, and the first of them (<c>Claim › policyId</c>), none when it is the contract itself. Never the points it is worth.
/// </summary>
public sealed record AgentFindingViewModel(string ApiName, string ApiVersion, string Criterion, int Count, IReadOnlyList<string> Places)
{
    internal static AgentFindingViewModel Of(ApiIdentity api, Lack lack) =>
        new(api.Name.Value, api.Version.Value, lack.Criterion, lack.Where.Count, lack.Where.First);
}
