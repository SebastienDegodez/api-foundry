using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published read model: each entry of the section <c>traffic</c> of a team space's <c>.foundry/mappings.yaml</c>, in file
/// order (E2.4, PRD §14).
/// </summary>
public sealed record MappedFlows(ValueList<MappedFlows.MappedFlow> Flows)
{
    /// <summary>The service as written, and the name and version of the API it binds it to.</summary>
    public sealed record MappedFlow(string Service, string ApiName, string ApiVersion);
}
