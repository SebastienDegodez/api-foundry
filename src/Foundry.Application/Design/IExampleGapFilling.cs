using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the design of the examples of a generation, its gaps filled by the AI of the team space when it allows one
/// (E4.4, E4.5). Its implementation keeps the journal, the outputs and the log of the AI calls, so it is a parameter of
/// the generation, not a read.
/// </summary>
public interface IExampleGapFilling
{
    ExampleDesign Design(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration);

    /// <summary>The async twin of <see cref="Design"/>: the same design, its AI calls awaited, cancelled by the caller's token.</summary>
    ValueTask<ExampleDesign> DesignAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration, CancellationToken cancellationToken);
}
