using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what Foundry and Microcks add to each API, as the passes kept it.</summary>
public interface IKeptContributionsGateway
{
    /// <summary>What was kept of this API, whatever its version; none while no pass counted it.</summary>
    Task<ContributionHistory?> OfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>What the last pass that counted it kept of each of these APIs; without those that cannot be read, which the next pass writes again.</summary>
    Task<IReadOnlyDictionary<ApiName, Contribution>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}
