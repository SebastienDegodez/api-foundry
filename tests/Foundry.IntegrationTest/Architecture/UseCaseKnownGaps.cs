namespace Foundry.IntegrationTest.Architecture;

/// <summary>
/// The use cases that still break the use case rules. The lists only shrink: a use case that leaves one never comes back,
/// a new use case never joins one. Move each to a port of its own feature (an adapter of Infrastructure asks the published
/// use case) or split it, then remove it here.
/// </summary>
internal static class UseCaseKnownGaps
{
    public static readonly string[] TakingAUseCase =
    [
    ];

    public static readonly string[] OverTheParameterBound =
    [
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
    ];

    /// <summary>The classes of Domain, Application and Infrastructure whose constructor still takes more than six parameters, measured.</summary>
    public static readonly string[] ConstructorsOverSixParameters =
    [
        "Foundry.Application.Catalogue.ApiOperationViewModel",
        "Foundry.Application.Catalogue.CatalogueCompatibilityChange",
        "Foundry.Application.Catalogue.CatalogueFieldRules",
        "Foundry.Application.Catalogue.MergedApiExample",
        "Foundry.Application.Catalogue.OperationExampleViewModel",
        "Foundry.Application.Catalogue.ProposedApiRecord",
        "Foundry.Application.Catalogue.VersionComparisonViewModel",
        "Foundry.Application.ContractAudits.Published.CompatibilityChangeViewModel",
        "Foundry.Application.ContractAudits.Published.ContractCorrectionViewModel",
        "Foundry.Application.ContractAudits.Published.DescribedRules",
        "Foundry.Application.ContractAudits.Published.FindingCorrectionViewModel",
        "Foundry.Application.Design.ArazzoExamplesViewModel+ArazzoStepView",
        "Foundry.Application.Design.ContractCoverageViewModel+ApiCoverage",
        "Foundry.Application.Design.ContractCoverageViewModel+UndocumentedOperationView",
        "Foundry.Application.Design.DivergenceId",
        "Foundry.Application.Design.FieldDivergenceListViewModel+DivergenceView",
        "Foundry.Application.Design.FieldDivergenceListViewModel+OperationDivergences",
        "Foundry.Application.Design.FollowUpViewModel",
        "Foundry.Application.Design.Published.PublishedScenarioWorkflows+ScenarioWorkflowView",
        "Foundry.Application.Design.Published.PublishedScenarioWorkflows+WorkflowStepView",
        "Foundry.Application.Design.TrafficCountsViewModel+OperationCountsView",
        "Foundry.Application.FirstLaunch.SetupOverviewViewModel",
        "Foundry.Application.Proposal.ContractCorrectionDraft",
        "Foundry.Application.Proposal.ContractCorrectionPreviewViewModel",
        "Foundry.Application.Proposal.ContractLinksPreview",
        "Foundry.Application.Proposal.CorrectionFinding",
        "Foundry.Application.Proposal.DecisionEntry",
        "Foundry.Application.Proposal.DeliveredExampleEntry",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.ProposalReviewViewModel",
        "Foundry.Application.Proposal.ProposalReviewViewModel+Item",
        "Foundry.Application.Proposal.ProposedCompatibilityChange",
        "Foundry.Application.Proposal.ProposedContractSummary",
        "Foundry.Application.Proposal.ProposedContractViewModel",
        "Foundry.Application.Proposal.Published.MergedExampleFact",
        "Foundry.Application.Proposal.Published.ProposedApi",
        "Foundry.Application.Proposal.TeamFolderChangePreviewViewModel",
        "Foundry.Application.Shared.ContractAudits.AuditSummaryViewModel",
        "Foundry.Application.Shared.Design.ConsolidatedContractViewModel",
        "Foundry.Application.Shared.Design.ConsolidatedContractViewModel+InferredFieldView",
        "Foundry.Application.Shared.Design.ScenarioWorkflows+ScenarioWorkflowView",
        "Foundry.Application.Shared.Design.ScenarioWorkflows+WorkflowStepView",
        "Foundry.Application.Shared.Proposal.ReviewItemDraft",
        "Foundry.Application.Shared.Proposal.SubmitProposalCommand",
        "Foundry.Application.Traffic.Published.ObservedExchange",
        "Foundry.Application.Traffic.TrafficReceptionSummaryViewModel",
        "Foundry.Infrastructure.Ai.CopilotCliEngine",
        "Foundry.Infrastructure.Ai.OpenAiCompatibleEngine",
        "Foundry.Infrastructure.Catalogue.StoredCatalogueApi",
        "Foundry.Infrastructure.Catalogue.StoredComparison",
        "Foundry.Infrastructure.Catalogue.StoredExample",
        "Foundry.Infrastructure.ContractAudits.StoredAudit",
        "Foundry.Infrastructure.Design.AiCallLine",
        "Foundry.Infrastructure.Design.DivergenceLine",
        "Foundry.Infrastructure.Design.StoredCount",
        "Foundry.Infrastructure.Proposal.JournalLine",
        "Foundry.Infrastructure.Proposal.OpenedLine",
        "Foundry.Infrastructure.Proposal.StoredExample",
        "Foundry.Infrastructure.Proposal.StoredProposal",
        "Foundry.Infrastructure.Proposal.StoredProposedContract",
    ];

    /// <summary>The published shared code that still uses a feature folder (a prefix: the type and its nested types).</summary>
    public static readonly string[] SharedUsingAFeature =
    [
    ];

    /// <summary>The adapters of Infrastructure that still depend on a use case (a type name: its nested types included). Each calls its upstream's published API instead.</summary>
    public static readonly string[] InfrastructureUsingAUseCase =
    [
    ];

    /// <summary>The types of a feature that reach another feature outside its <c>Published</c> namespace (a type name: its nested types included).</summary>
    public static readonly string[] FeaturesReachingAnotherFeature =
    [
    ];

    /// <summary>The types of a <c>Published</c> namespace that break its contract today: none.</summary>
    public static readonly string[] PublishedBreakingTheirContract =
    [
    ];

    /// <summary>
    /// The domain services that reference a port (a type name: nested types included), measured.
    /// </summary>
    public static readonly string[] DomainServicesReferencingAPort =
    [
    ];

    /// <summary>The command handlers that break CQS today (a use case name: its command carries no identifier, or it returns a value), measured.</summary>
    public static readonly string[] CommandHandlersBreakingCqs =
    [
        "Foundry.Application.Catalogue.ProjectApiExamplesUseCase",
        "Foundry.Application.Catalogue.ProjectApiOperationsUseCase",
        "Foundry.Application.Catalogue.ProjectCatalogueUseCase",
        "Foundry.Application.Design.CountObservedTrafficUseCase",
        "Foundry.Application.Design.SumTrafficCountsUseCase",
        "Foundry.Application.FirstLaunch.SetUpTeamSpaceUseCase",
        "Foundry.Application.Proposal.FollowOpenedPullRequestsUseCase",
        "Foundry.Application.Proposal.ForgetExpiredProposalsUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.ReadMicrocksExamplesUseCase",
        "Foundry.Application.Shared.Proposal.SubmitProposalUseCase",
        "Foundry.Application.Shared.TeamContext.DiscardTeamValueUseCase",
        "Foundry.Application.TeamSpace.DiscardLearnedValueUseCase",
    ];

    /// <summary>The use cases that handle a query and hold a port whose members also write (a use case name), measured.</summary>
    public static readonly string[] QueryHandlersHoldingAWritingPort =
    [
        "Foundry.Application.Catalogue.ReadApiChangesUseCase",
        "Foundry.Application.Catalogue.ReadApiOperationUseCase",
        "Foundry.Application.Catalogue.ReadCatalogueUseCase",
        "Foundry.Application.Catalogue.ReadProposedContractUseCase",
        "Foundry.Application.Catalogue.SearchCatalogueUseCase",
        "Foundry.Application.Design.ListAiUsageUseCase",
        "Foundry.Application.Design.ListDivergenceFollowUpsUseCase",
        "Foundry.Application.Design.ReadDivergenceFollowUpUseCase",
        "Foundry.Application.Design.ReadTrafficCountsUseCase",
        "Foundry.Application.Design.RetrieveContractDeparturesUseCase",
        "Foundry.Application.Proposal.ListContractChangesUseCase",
        "Foundry.Application.Proposal.ListDecisionsUseCase",
        "Foundry.Application.Proposal.ListDeliveredExamplesUseCase",
        "Foundry.Application.Proposal.RetrieveAutomaticMergeUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamMemoryUseCase",
    ];

    /// <summary>The application classes that hold a port without being a use case, a handler or a published implementation (a type name), measured.</summary>
    public static readonly string[] ClassesHoldingAPort = [];

    /// <summary>The types of the source that wait for a task (<c>Task.Wait</c>, <c>Result</c>, a <c>GetResult</c> outside an await), measured.</summary>
    public static readonly string[] BlockingOnATask = [];

    /// <summary>The source files that default a cancellation token (<c>CancellationToken.None</c>, a parameter <c>= default</c>), measured.</summary>
    public static readonly string[] DefaultingACancellationToken = [];
}
