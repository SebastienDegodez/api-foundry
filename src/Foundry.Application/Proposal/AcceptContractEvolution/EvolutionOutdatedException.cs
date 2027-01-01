using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Refusal: the file of the contract of this API changed since the evolution was proposed, and a change of it no longer has its place.</summary>
public sealed class EvolutionOutdatedException(ApiName api) : Exception(Reason)
{
    public const string Reason = "EvolutionOutdated";

    public ApiName Api { get; } = api;
}
