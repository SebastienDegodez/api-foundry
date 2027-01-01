using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The catalogue serves no OpenAPI nor AsyncAPI contract in force of this API to this person: one they do not see answers as one that does not exist (NFR-02).</summary>
public sealed class NoContractToEvolveException(ApiName api) : Exception(Reason)
{
    public const string Reason = "NoContractToEvolve";

    public ApiName Api { get; } = api;
}
