using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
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
        IProposalSubmissions submissions, AlgorithmCatalog catalog, IDrawSource draws) =>
        With(settings, contractReader, writer, submissions, catalog, draws, new NoExampleGapFilling());

    /// <summary>A proposal whose team space may choose an AI provider among the engines enabled for it (E4.5).</summary>
    internal static ProposeContractExamplesUseCase Of(IGenerationSettings settings, IContractReaderGateway contractReader, IApiExamplesWriterGateway writer,
        IProposalSubmissions submissions, AlgorithmCatalog catalog, IDrawSource draws, IAiChoices choices, IAiEngineGateway engine,
        IAiUsageJournalGateway journal, ITeamSkills teamSkills, IAiOutputsGateway outputs, IGapFillingLog log) =>
        With(settings, contractReader, writer, submissions, catalog, draws,
            ExampleGapFillings.WithAi(choices, engine, journal, teamSkills, outputs, log));

    private static ProposeContractExamplesUseCase With(IGenerationSettings settings, IContractReaderGateway contractReader, IApiExamplesWriterGateway writer,
        IProposalSubmissions submissions, AlgorithmCatalog catalog, IDrawSource draws, IExampleGapFilling gaps) =>
        new(new ExampleGenerationSourceReader(
                new ExampleGenerationReads(settings, contractReader, writer, draws, catalog),
                new ExampleOwnershipReads(new AdmittingOwnedApis(), new UnreadRepositoryOwners(), new UnreadTeamRepositoryReads(),
                new UnreadRepositoryContracts(), new UnreadMicrocks())),
            gaps, submissions);

    /// <summary>The API ownership of a scenario with no owner to check: every team may change every API.</summary>
    private sealed class AdmittingOwnedApis : IOwnedApis
    {
        public IReadOnlyList<OwnedApi> Imported() => [];

        public IReadOnlyList<OwnedApi> Served() => [];

        public ApiOwner OfImported(ApiIdentity api) => ApiOwner.Common();

        public ApiOwner OfRepository(RepositoryName repository) => ApiOwner.Common();

        public void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract)
        {
        }
    }
}
