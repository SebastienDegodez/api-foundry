using Foundry.UnitTest.Authorization;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The production example proposal of an uploaded contract (<see cref="ProposeContractExamplesUseCase"/>) on test ports: the
/// generation reads, the gap filling and the submissions the scenario gives, the API ownership admitting every team, as a
/// scenario that generates examples without an owner check expects. Each call is the production wiring of the generation.
/// </summary>
internal static class ContractExampleProposals
{
    /// <summary>A proposal on an instance with no AI: no team space allows an AI provider.</summary>
    internal static ProposeContractExamplesUseCase Of(IGenerationSettings settings, IContractReaderGateway contractReader, IApiExamplesWriterGateway writer,
        AlgorithmCatalog catalog, IDrawSource draws, IUserAuthorization? user = null) =>
        new(SourcesOf(settings, contractReader, writer, catalog, draws), new NoGapAnswers(), user ?? Contributor.OfTheTeam);

    /// <summary>
    /// A generation whose team space may choose an AI provider among the engines enabled for it (E4.5): the entry point's
    /// sequence, the AI asked and its answers kept, then the proposal read from them.
    /// </summary>
    internal static AiGeneration Of(IGenerationSettings settings, IContractReaderGateway contractReader, IApiExamplesWriterGateway writer,
        AlgorithmCatalog catalog, IDrawSource draws, IAiChoices choices, IAiEngineGateway engine,
        IAiUsageJournalGateway journal, ITeamSkills teamSkills, IAiOutputsGateway outputs, IGapFillingLog log,
        StoreWriteBudget? budget = null)
    {
        var sources = SourcesOf(settings, contractReader, writer, catalog, draws);
        var answers = new ProposalGapAnswers(TimeProvider.System);
        return new AiGeneration(
            new FillExampleGapsUseCase(sources, ExampleGapFillings.WithAi(choices, engine, journal, teamSkills, outputs, log, budget), answers, new NoHiddenApis(), Contributor.OfTheTeam),
            new ProposeContractExamplesUseCase(sources, new StoredAiAnswers(answers), Contributor.OfTheTeam));
    }

    private static ExampleGenerationSourceReader SourcesOf(IGenerationSettings settings, IContractReaderGateway contractReader, IApiExamplesWriterGateway writer,
        AlgorithmCatalog catalog, IDrawSource draws) =>
        new(new ExampleGenerationReads(settings, contractReader, writer, draws, catalog),
            new ExampleOwnershipReads(new AdmittingOwnedApis(), new UnreadRepositoryOwners(), new UnreadTeamRepositoryReads(),
                new UnreadRepositoryContracts(), new UnreadMicrocks()),
            new UnreadScenarioLinks());
}
