using Foundry.Application.Design;
using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The gap fillings of a composition. <see cref="WithAi"/> is the one of an instance that enables AI engines: each design is
/// answered by the AI gap filling (<c>AiGapFilling</c>) (E4.4, E4.5), which decides. The factory holds no port itself, so the composition
/// root calls it and keeps the ports it hands over.
/// </summary>
internal static class ExampleGapFillings
{
    public static IExampleGapFilling WithAi(
        IAiChoices choices, IAiEngineGateway engine, IAiUsageJournalGateway journal, ITeamSkills skills, IAiOutputsGateway outputs, IGapFillingLog log,
        StoreWriteBudget? budget = null) =>
        new AiGapFilling(choices, engine, journal, skills, outputs, log) { Budget = budget ?? StoreWriteBudget.Default };
}
