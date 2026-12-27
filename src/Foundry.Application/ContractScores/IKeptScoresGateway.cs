using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: the last score of the contract of each API, as the passes kept them.</summary>
public interface IKeptScoresGateway
{
    /// <summary>The last score kept of this API, whatever its version; none while it was never scored.</summary>
    Task<KeptScore?> OfAsync(ApiName api, CancellationToken cancellationToken);
}
