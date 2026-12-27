using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Query: the status of the contract of each API, for the agents and for the humans, as the person who asks may read them; only those of <c>Among</c> when it is given.</summary>
public sealed record ReadContractScoresQuery(IReadOnlyCollection<ApiName>? Among = null);
