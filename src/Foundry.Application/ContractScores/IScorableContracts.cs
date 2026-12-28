using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: the contracts the score judges, those of the APIs the last pass of the catalogue kept, read in the catalogue.</summary>
public interface IScorableContracts
{
    /// <summary>The APIs that have an OpenAPI contract, each in the version the catalogue shows; none before the first pass.</summary>
    Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken);

    /// <summary>The text of the contract of this version of the API; none while the catalogue kept none of it, or when Microcks holds none.</summary>
    Task<ScorableContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}

/// <summary>The contract of an API to score: the text that names it, with the state of the card of its agent, and its content.</summary>
public sealed record ScorableContract(ScoredText Text, string Content);
