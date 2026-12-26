using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Port: the contract a trusted pipeline reads (EP-007).</summary>
public interface IPipelineContracts
{
    /// <summary>
    /// The contract in force of the API, as the catalogue serves it to this team space, which owns it; refused with
    /// <see cref="PipelineContractNotInForceException"/> or <see cref="PipelineContractUnreadableException"/>.
    /// </summary>
    Task<PipelineContract> InForceAsync(ApiName api, TeamSpaceId space, CancellationToken cancellationToken);
}

/// <summary>The contract in force of an API: its version, and its text.</summary>
public sealed record PipelineContract(ApiVersion Version, string Content);
