using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Refusal: the repository of the team holds no readable contract of this API on its main branch, so the evolution has no file to change.</summary>
public sealed class ContractFileNotFoundException(ApiName api) : Exception(Reason)
{
    public const string Reason = "ContractFileNotFound";

    public ApiName Api { get; } = api;
}
