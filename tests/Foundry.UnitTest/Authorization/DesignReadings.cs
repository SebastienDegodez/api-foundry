using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of Test design, by the name the feature gives them.</summary>
internal static class DesignReadings
{
    private static readonly ContractDocument Contract = new("acme-payments.yaml", "openapi: 3.1.0");
    private static readonly ContractLocation Location = ContractLocation.Of(Forge.GitHub, "acme/payments", "main", "api/acme-payments.yaml");
    private static readonly FeatureDocument Feature = new("payments.feature", "Feature: Payments");
    private static readonly ApiIdentity Api = new(new ApiName("acme-payments"), new ApiVersion("1.0"));
    private static readonly OperationKey Operation = new("GET /payments");
    private static readonly DivergenceId Divergence = new("acme-payments", "1.0", "GET /payments", "200", "body", "status", "value-outside-enum");

    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["les liaisons des flux"] = (ports, space, user, token) =>
            new BindTrafficFlowsUseCase(ports.Of<ITrafficDesignSources>(), ports.Of<IGraphQlTrafficSources>(), user)
                .BindAsync(space, token).AsTask(),
        ["les flux candidats"] = (ports, space, user, token) =>
            new ListTrafficCandidatesUseCase(ports.Of<ITrafficDesignSources>(), ports.Of<IGraphQlTrafficSources>(), user)
                .ListAsync(space, token).AsTask(),
        ["la couverture du contrat"] = (ports, space, user, token) =>
            new MeasureContractCoverageUseCase(ports.Of<IContractCoverageSources>(), user)
                .HandleAsync(new MeasureContractCoverageQuery(space), token).AsTask(),
        ["les comptages du trafic"] = (ports, space, user, token) =>
            new ReadTrafficCountsUseCase(ports.Of<IKeptSummedTrafficCountsGateway>(), ports.Of<ITeamContractSources>(), ports.Of<IContractReaderGateway>(), user)
                .HandleAsync(new ReadTrafficCountsQuery(space), token).AsTask(),
        ["les écarts des champs"] = (ports, space, user, token) =>
            new ListFieldDivergencesUseCase(ports.Of<ITrafficDesignSources>(), user)
                .HandleAsync(new ListFieldDivergencesQuery(space), token).AsTask(),
        ["les suivis des écarts"] = (ports, space, user, token) =>
            new ListDivergenceFollowUpsUseCase(ports.Of<ITrafficDesignSources>(), ports.Of<ITeamDivergenceSettingsGateway>(), ports.Of<IKeptDivergenceDecisionsGateway>(), DivergenceDecisionsBound.Default, user)
                .HandleAsync(new ListDivergenceFollowUpsQuery(space), token).AsTask(),
        ["le suivi d'un écart"] = (ports, space, user, token) =>
            new ReadDivergenceFollowUpUseCase(ports.Of<ITrafficDesignSources>(), ports.Of<ITeamDivergenceSettingsGateway>(), ports.Of<IKeptDivergenceDecisionsGateway>(), DivergenceDecisionsBound.Default, user)
                .HandleAsync(new ReadDivergenceFollowUpQuery(space, Divergence), token).AsTask(),
        ["le test Microcks d'un écart"] = (ports, space, user, token) =>
            new ProposeMicrocksTestUseCase(ports.Of<ITrafficDesignSources>(), ports.Of<IMicrocksServicesGateway>(), user)
                .HandleAsync(new ProposeMicrocksTestQuery(space, Api, Operation), token).AsTask(),
        ["les valeurs proposées aux dictionnaires"] = (ports, space, user, token) =>
            new ListDictionaryProposalsUseCase(ports.Of<IObservedExchanges>(), ports.Of<ITeamDictionaries>(), ports.Of<ITeamValueDiscards>(), user)
                .ListAsync(space, token).AsTask(),
        ["une valeur proposée aux dictionnaires"] = (ports, space, user, token) =>
            new ListDictionaryProposalsUseCase(ports.Of<IObservedExchanges>(), ports.Of<ITeamDictionaries>(), ports.Of<ITeamValueDiscards>(), user)
                .ProposedAsync(space, "customer.id", "CUS-1", token).AsTask(),
        ["les algorithmes"] = (ports, space, user, token) =>
            new ListAlgorithmsUseCase(AlgorithmCatalog.Of([]), ports.Of<IDisabledAlgorithms>(), user)
                .HandleAsync(new ListAlgorithmsQuery(space), token),
        ["le contrôle d'un fichier de scénarios"] = (ports, space, user, token) =>
            new CheckScenarioFileUseCase(ports.Of<IContractReaderGateway>(), ports.Of<IScenarioLinkSources>(), user)
                .CheckAsync(new CheckScenarioFileQuery(space, Contract, Feature), token).AsTask(),
        ["les scénarios reliés au contrat"] = (ports, space, user, token) =>
            new TraceScenariosUseCase(ports.Of<IContractReaderGateway>(), ports.Of<IScenarioLinkSources>(), user)
                .TraceAsync(new TraceScenariosQuery(space, Contract, [Feature]), token).AsTask(),
        ["la couverture des transitions"] = (ports, space, user, token) =>
            new ReportTransitionCoverageUseCase(ports.Of<IWorkflowContractsGateway>(), ports.Of<IWorkflowTeamInputsGateway>(), user)
                .ReportAsync(new ReportTransitionCoverageQuery(space, Contract), token).AsTask(),
        ["les exemples d'un workflow Arazzo"] = (ports, space, user, token) =>
            new ReadArazzoExamplesUseCase(ports.Of<IArazzoExampleSources>(), ports.Of<IDrawSource>(), user)
                .HandleAsync(new ReadArazzoExamplesQuery(space, Contract, new ArazzoDocument("pay.arazzo.yaml", "arazzo: 1.1.0")), token).AsTask(),
        ["les exemples générés par la CLI"] = (ports, space, user, token) =>
            new GeneratePipelineExamplesUseCase(ports.Of<IExampleGenerationReads>(), ports.Of<IApiMetadataWriterGateway>(), ports.Of<IApiMetadataFolderGateway>(), user)
                .GenerateAsync(new GenerateExamplesQuery("acme-payments-1.0", space, Contract), token).AsTask(),
        ["un contrat importé à modifier"] = (ports, space, user, token) =>
            new RetrieveChangeableImportedContractUseCase(ports.Of<IOwnedApis>(), ports.Of<IMicrocksContractsGateway>(), ports.Of<IHiddenApis>(), user)
                .RetrieveAsync(space, Api, token).AsTask(),
        ["un contrat du dépôt"] = (ports, space, user, token) =>
            new RetrieveRepositoryContractUseCase(ports.Of<IRepositoryContractsGateway>(), ports.Of<IDesignRepositoryReads>(), user)
                .HandleAsync(new RetrieveRepositoryContractQuery(space, Location), token).AsTask(),
    };
}
