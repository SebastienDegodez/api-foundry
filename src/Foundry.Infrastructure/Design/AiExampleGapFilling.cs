using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Adapter of <see cref="IExampleGapFilling"/> for the AI engines of the instance: it holds the AI ports and answers each
/// design with <see cref="AiGapFilling"/>, which decides (E4.4, E4.5). It decides nothing itself.
/// </summary>
internal sealed class AiExampleGapFilling(
    IAiChoices choices,
    IAiEngineGateway engine,
    IAiUsageJournalGateway journal,
    ITeamSkills teamSkills,
    IAiOutputsGateway aiOutputs,
    IGapFillingLog log) : IExampleGapFilling
{
    private readonly AiGapFilling gapFilling = new(choices, engine, journal, teamSkills, aiOutputs, log);

    public ExampleDesign Design(TeamSpaceId teamSpaceId, ExampleDesigner designer, RestContract contract, ValueResolution resolution, AiRegeneration regeneration) =>
        gapFilling.Design(teamSpaceId, designer, contract, resolution, regeneration);
}
