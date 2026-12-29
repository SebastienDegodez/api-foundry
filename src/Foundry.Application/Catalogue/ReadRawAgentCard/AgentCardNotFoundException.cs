using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: no card of an agent is published for the API.</summary>
public sealed class AgentCardNotFoundException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AgentCardNotFound";

    public ApiName Api { get; } = api;
}
