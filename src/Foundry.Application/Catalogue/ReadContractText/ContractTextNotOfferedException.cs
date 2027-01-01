using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>The contract of the API is neither an OpenAPI nor an AsyncAPI one: no agent reads its text, nor proposes a change of it (FR-204).</summary>
public sealed class ContractTextNotOfferedException(ApiName api) : Exception(Reason)
{
    public const string Reason = "ContractTextNotOffered";

    public ApiName Api { get; } = api;
}
