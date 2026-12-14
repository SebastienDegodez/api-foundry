using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The gap filling of a composition that offers no AI: no team space allows an AI provider, so the design stands as the
/// designer gives it, the gaps left for a person to complete (what <see cref="AiGapFilling"/> does with no provider).
/// </summary>
internal sealed class NoExampleGapFilling : IExampleGapFilling
{
    public ExampleDesign Design(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration) =>
        designer.Design(contract, resolution);

    public ValueTask<ExampleDesign> DesignAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken) =>
        ValueTask.FromResult(designer.Design(contract, resolution));
}
