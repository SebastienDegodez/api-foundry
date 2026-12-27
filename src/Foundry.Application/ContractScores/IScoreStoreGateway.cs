using Foundry.Domain.ContractScores;

namespace Foundry.Application.ContractScores;

/// <summary>Port: where the passes keep the last score of the contract of each API.</summary>
public interface IScoreStoreGateway : IKeptScoresGateway
{
    /// <summary>Keeps this score in place of the last one of the same API.</summary>
    Task WriteAsync(KeptScore score, CancellationToken cancellationToken);
}
