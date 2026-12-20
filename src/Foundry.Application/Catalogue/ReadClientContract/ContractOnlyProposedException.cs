using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Refusal: the API has only a contract proposed from its traffic, never a verified one, so no typed client is generated
/// from it (FR-401, EP-004-S02 Q3).
/// </summary>
public sealed class ContractOnlyProposedException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractOnlyProposed";

    public ApiName Api { get; } = api;
}
