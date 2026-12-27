using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: the last score of the contract of each API, as the passes kept them.</summary>
public interface IKeptScoresGateway
{
    /// <summary>The last score kept of this API, whatever its version, and its moves; none while it was never scored.</summary>
    Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>The last score kept of each of these APIs, in no order; without those that cannot be read, which the next pass writes again.</summary>
    Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken);
}
