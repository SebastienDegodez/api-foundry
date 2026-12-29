using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of Proposal and decision, by the name the feature gives them.</summary>
internal static class ProposalReadings
{
    private static readonly ProposalId Proposal = new("acme-payments-1.0");
    private static readonly ContractDocument Contract = new("acme-payments.yaml", "openapi: 3.1.0");
    private static readonly CorrelationView Correlation = new("X-Correlation-Id", false);
    private static readonly ApiIdentity Api = new(new ApiName("acme-payments"), new ApiVersion("1.0"));
    private static readonly ReviewItemKey Example = new(new OperationKey("GET /payments"), new ItemName("One payment"));
    private static readonly TeamFolderChangeId FolderChange =
        new(new DictionaryEdit("currencies.csv", "code\nEUR\n"), RepositoryBranch.Of(Forge.GitHub, "acme/payments", "main"));

    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["une proposition"] = (ports, space, user, token) =>
            new RetrieveProposalUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new RetrieveProposalQuery(Proposal, space), token),
        ["le résumé des propositions ouvertes"] = (ports, space, user, token) =>
            new SummarizeOpenProposalsUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new SummarizeOpenProposalsQuery(space), token),
        ["le contrat d'une proposition"] = (ports, space, user, token) =>
            new RetrieveSourceContractUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new RetrieveSourceContractQuery(Proposal, space), token),
        ["la proposition d'un retrait"] = (ports, space, user, token) =>
            new RetrieveWithdrawalUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new RetrieveWithdrawalQuery(space, Proposal), token),
        ["le contrôle d'une valeur corrigée"] = (ports, space, user, token) =>
            new ValidateEditedValueUseCase(ports.Of<IProposalRepository>(), ports.Of<IValueConformance>(), user)
                .HandleAsync(new ValidateEditedValueQuery(Proposal, space, Example, new ValueEdit("response.body.id", "PAY-1")), token),
        ["la couverture des opérations"] = (ports, space, user, token) =>
            new ReportOperationCoverageUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new ReportOperationCoverageQuery(Proposal, space, [Example.Operation]), token).AsTask(),
        ["les traces des scénarios"] = (ports, space, user, token) =>
            new ReportScenarioTracesUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new ReportScenarioTracesQuery(Proposal, space), token),
        ["les notes sur les valeurs"] = (ports, space, user, token) =>
            new ReportValueNotesUseCase(ports.Of<IProposalRepository>(), user)
                .HandleAsync(new ReportValueNotesQuery(Proposal, space), token).AsTask(),
        ["les contrats proposés"] = (ports, space, user, token) =>
            new ListProposedContractsUseCase(ports.Of<IProposedContractRepository>(), user)
                .HandleAsync(new ListProposedContractsQuery(space), token),
        ["un contrat proposé"] = (ports, space, user, token) =>
            new RetrieveProposedContractUseCase(ports.Of<IProposedContractRepository>(), user)
                .HandleAsync(new RetrieveProposedContractQuery(space, "contract-1"), token),
        ["les décisions"] = (ports, space, user, token) =>
            new ListDecisionsUseCase(ports.Of<IKeptDecisionsGateway>(), ports.Of<IProposalRepository>(), user)
                .HandleAsync(ListDecisionsQuery.Of(space), token),
        ["les changements de contrat"] = (ports, space, user, token) =>
            new ListContractChangesUseCase(ports.Of<IKeptContractChangesGateway>(), user)
                .HandleAsync(new ListContractChangesQuery(space), token),
        ["les exemples livrés"] = (ports, space, user, token) =>
            new ListDeliveredExamplesUseCase(ports.Of<IKeptDeliveredExamplesGateway>(), ports.Of<IKeptMicrocksReadingsGateway>(), TimeSpan.FromDays(1), TimeProvider.System, user)
                .HandleAsync(new ListDeliveredExamplesQuery(space), token),
        ["l'aperçu d'une livraison"] = (ports, space, user, token) =>
            new PreviewDeliveryUseCase(ports.Of<IProposalRepository>(), ports.Of<IDeliverySources>(), user)
                .HandleAsync(new PreviewDeliveryQuery(Proposal, space), token).AsTask(),
        ["les contrôles d'une livraison"] = (ports, space, user, token) =>
            new CheckDeliveryUseCase(ports.Of<IProposalRepository>(), ports.Of<IDeliverySources>(), user)
                .HandleAsync(new CheckDeliveryQuery(Proposal.Value, space), token).AsTask(),
        ["l'export d'une livraison"] = (ports, space, user, token) =>
            new ExportDeliveryUseCase(ports.Of<IProposalRepository>(), ports.Of<IDeliverySources>(), ports.Of<IArchiveWriterGateway>(), user)
                .HandleAsync(new ExportDeliveryQuery(Proposal, space), token).AsTask(),
        ["l'archive des exemples"] = (ports, space, user, token) =>
            new DownloadExamplesArchiveUseCase(ports.Of<IProposalRepository>(), ports.Of<IArchiveWriterGateway>(), user)
                .HandleAsync(new DownloadExamplesArchiveQuery(Proposal, space), token).AsTask(),
        ["la description d'une pull request"] = (ports, space, user, token) =>
            new PreparePullRequestDescriptionUseCase(ports.Of<IProposalRepository>(), ports.Of<IDeliverySources>(), user)
                .HandleAsync(new PreparePullRequestDescriptionQuery(Proposal, space), token),
        ["la fusion automatique"] = (ports, space, user, token) =>
            new RetrieveAutomaticMergeUseCase(ports.Of<IProposalRepository>(), ports.Of<IAutomaticMergeRepository>(), ports.Of<ITeamAcceptanceRules>(), user)
                .HandleAsync(new RetrieveAutomaticMergeQuery(Proposal, space), token),
        ["la pull request d'une proposition"] = (ports, space, user, token) =>
            new RetrieveOpenedPullRequestUseCase(ports.Of<IProposalRepository>(), ports.Of<IOpenedPullRequestSources>(), user)
                .HandleAsync(new RetrieveOpenedPullRequestQuery(Proposal, space), token).AsTask(),
        ["la pull request d'une correction"] = (ports, space, user, token) =>
            new RetrieveOpenedContractCorrectionUseCase(ports.Of<IOpenedContractChanges>(), user)
                .HandleAsync(new RetrieveOpenedContractCorrectionQuery(space, new ContractCorrectionId(Contract.Name, "digest")), token).AsTask(),
        ["la pull request d'une mise à jour"] = (ports, space, user, token) =>
            new RetrieveOpenedContractUpdateUseCase(ports.Of<IOpenedContractChanges>(), user)
                .HandleAsync(new RetrieveOpenedContractUpdateQuery(space, new ContractUpdateId(Api, "digest")), token).AsTask(),
        ["la pull request du dossier d'équipe"] = (ports, space, user, token) =>
            new RetrieveOpenedTeamFolderPullRequestUseCase(ports.Of<ITeamFolderRevisionSources>(), ports.Of<IPullRequestForgeGateway>(), user)
                .HandleAsync(new RetrieveOpenedTeamFolderPullRequestQuery(space, FolderChange), token).AsTask(),
        ["l'aperçu des workflows de scénarios"] = (ports, space, user, token) =>
            new PreviewScenarioWorkflowsUseCase(ports.Of<IScenarioWorkflowComposition>(), ports.Of<IAsyncDeliveryChecks>(), ports.Of<IContractLinkProposals>(), user)
                .PreviewAsync(new PreviewScenarioWorkflowsQuery(space, Contract, []), token).AsTask(),
        ["le fichier d'un workflow de scénario"] = (ports, space, user, token) =>
            new DownloadScenarioWorkflowUseCase(ports.Of<IScenarioWorkflowComposition>(), ports.Of<IAsyncDeliveryChecks>(), user)
                .DownloadAsync(new DownloadScenarioWorkflowQuery(space, Contract, [], "pay", "digest"), token).AsTask(),
        ["les liens du contrat"] = (ports, space, user, token) =>
            new DownloadContractLinksUseCase(ports.Of<IScenarioWorkflowComposition>(), ports.Of<IContractLinkProposals>(), user)
                .DownloadAsync(new DownloadContractLinksQuery(space, Contract, [], "digest"), token).AsTask(),
        ["l'aperçu des workflows du trafic"] = (ports, space, user, token) =>
            new PreviewTrafficWorkflowsUseCase(ports.Of<ITrafficWorkflowComposition>(), ports.Of<IAsyncDeliveryChecks>(), user)
                .PreviewAsync(new PreviewTrafficWorkflowsQuery(space, Contract, Correlation), token).AsTask(),
        ["le fichier d'un workflow du trafic"] = (ports, space, user, token) =>
            new DownloadTrafficWorkflowUseCase(ports.Of<ITrafficWorkflowComposition>(), ports.Of<IAsyncDeliveryChecks>(), user)
                .DownloadAsync(new DownloadTrafficWorkflowQuery(space, Contract, Correlation, "pay", "digest"), token).AsTask(),
        ["le contrat tiré du trafic"] = (ports, space, user, token) =>
            new DownloadTrafficContractUseCase(ports.Of<IProposedContractRepository>(), ports.Of<IAsyncDeliveryChecks>(), ports.Of<ITrafficContractConsolidation>(), user)
                .DownloadAsync(new DownloadTrafficContractQuery(space, "payments", "digest"), token).AsTask(),
    };
}
