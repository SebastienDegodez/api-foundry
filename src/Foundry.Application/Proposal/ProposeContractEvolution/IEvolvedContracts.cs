using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the contracts an agent proposes to change.</summary>
public interface IEvolvedContracts
{
    /// <summary>
    /// The contract in force of this API, as its team wrote it, for a person of these teams; refused with <see cref="NoContractToEvolveException"/>
    /// or <see cref="ContractToEvolveUnreadableException"/>.
    /// </summary>
    Task<EvolvedContract> InForceAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>Whether this text is a contract Foundry reads, of the API of this name.</summary>
    bool IsOf(ApiName api, string contract);
}

/// <summary>The contract in force of an API: its version and its words.</summary>
public sealed record EvolvedContract(ApiIdentity Api, ContractWords Words);
