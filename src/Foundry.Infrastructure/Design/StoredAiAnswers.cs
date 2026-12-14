using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Forwarding adapter of <see cref="IExampleGapAnswers"/>: it hands the reads of the AI choices, the enabled engines, the
/// skills and the kept AI outputs it holds to <see cref="StoredGapAnswers"/>, which decides. It asks no AI and writes nothing.
/// </summary>
internal sealed class StoredAiAnswers(IAiChoices choices, IAiEngineGateway engines, ITeamSkills teamSkills, IAiOutputsGateway outputs) : IExampleGapAnswers
{
    public ValueTask<ExampleDesign> DesignAsync(
        TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, CancellationToken cancellationToken) =>
        StoredGapAnswers.DesignAsync(choices.OfAsync, engines.Enabled, teamSkills.OfAsync, outputs.WrittenAsync, teamSpaceId, designer, contract, resolution, cancellationToken);
}
