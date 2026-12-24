using Foundry.UnitTest.Authorization;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The production scenario proposal (<see cref="ProposeScenarioExamplesUseCase"/>) on test ports: the generation reads of the
/// scenario, its scenario links, with the API ownership the scenario gives. Only the reads of the scenario
/// path answer; the other ownership reads throw, so a path that reads them fails at once.
/// </summary>
internal static class ScenarioExampleProposals
{
    internal static ProposeScenarioExamplesUseCase Of(IGenerationSettings settings, IContractReaderGateway contractReader, IScenarioLinkSources scenarioLinks,
        IApiExamplesWriterGateway writer, IDrawSource draws, IOwnedApis owned) =>
        new(new ExampleGenerationSourceReader(
                new ExampleGenerationReads(settings, contractReader, writer, draws, AlgorithmCatalog.Of([])),
                new ExampleOwnershipReads(owned, new UnreadRepositoryOwners(), new UnreadTeamRepositoryReads(),
                new UnreadRepositoryContracts(), new UnreadMicrocks()),
                scenarioLinks), Contributor.OfTheTeam);
}
