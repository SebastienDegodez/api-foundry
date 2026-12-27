using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: where the passes keep what Foundry and Microcks add to each API, and how it moved.</summary>
public interface IContributionStoreGateway : IKeptContributionsGateway
{
    /// <summary>Keeps this history in place of the one of the same API.</summary>
    Task WriteAsync(ApiName api, ContributionHistory history, CancellationToken cancellationToken);
}
