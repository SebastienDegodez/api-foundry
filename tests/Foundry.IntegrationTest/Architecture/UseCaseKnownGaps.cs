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

    /// <summary>
    /// The use cases that act for a team space and do not check the user's right to it yet (src/AGENTS.md section 11): only
    /// the API checks it. Each leaves the list when it is next changed.
    /// </summary>
    public static readonly string[] NotCheckingTheUser =
    [
        "Foundry.Application.Catalogue.AcceptMigrationGuideUseCase",
        "Foundry.Application.Catalogue.AnnounceServiceEndUseCase",
        "Foundry.Application.Catalogue.ReadApiCalendarUseCase",
        "Foundry.Application.Catalogue.ReadConsumerNoticesUseCase",
        "Foundry.Application.Catalogue.RejectMigrationGuideUseCase",
        "Foundry.Application.Catalogue.ReviewMigrationGuidesUseCase",
        "Foundry.Application.ContractAudits.AuditContractsUseCase",
        "Foundry.Application.ContractAudits.ListAuditRulesUseCase",
        "Foundry.Application.ContractAudits.ListContractAuditsUseCase",
        "Foundry.Application.ContractAudits.ListContractSourcesUseCase",
        "Foundry.Application.ContractAudits.RetrieveContractAuditUseCase",
        "Foundry.Application.Design.BindTrafficFlowsUseCase",
        "Foundry.Application.Design.CheckScenarioFileUseCase",
        "Foundry.Application.Design.ConfirmPathPatternUseCase",
        "Foundry.Application.Design.CorrectPathPatternUseCase",
        "Foundry.Application.Design.DecideDivergenceUseCase",
        "Foundry.Application.Design.FillExampleGapsUseCase",
        "Foundry.Application.Design.GenerateArazzoExamplesUseCase",
        "Foundry.Application.Design.GeneratePipelineExamplesUseCase",
        "Foundry.Application.Design.ListAlgorithmsUseCase",
        "Foundry.Application.Design.ListDictionaryProposalsUseCase",
        "Foundry.Application.Design.ListDivergenceFollowUpsUseCase",
        "Foundry.Application.Design.ListFieldDivergencesUseCase",
        "Foundry.Application.Design.ListPathPatternsUseCase",
        "Foundry.Application.Design.ListTrafficCandidatesUseCase",
        "Foundry.Application.Design.MeasureContractCoverageUseCase",
        "Foundry.Application.Design.ProposeContractExamplesUseCase",
        "Foundry.Application.Design.ProposeImportedApiExamplesUseCase",
        "Foundry.Application.Design.ProposeMicrocksTestUseCase",
        "Foundry.Application.Design.ProposeRepositoryContractExamplesUseCase",
        "Foundry.Application.Design.ProposeScenarioExamplesUseCase",
        "Foundry.Application.Design.ProposeTrafficExamplesUseCase",
        "Foundry.Application.Design.ReadArazzoExamplesUseCase",
        "Foundry.Application.Design.ReadDivergenceFollowUpUseCase",
        "Foundry.Application.Design.ReadTrafficCountsUseCase",
        "Foundry.Application.Design.ReportTransitionCoverageUseCase",
        "Foundry.Application.Design.RetrieveChangeableImportedContractUseCase",
        "Foundry.Application.Design.RetrieveRepositoryContractUseCase",
        "Foundry.Application.Design.TraceScenariosUseCase",
        "Foundry.Application.Proposal.AcceptAutomaticallyUseCase",
        "Foundry.Application.Proposal.AcceptItemUseCase",
        "Foundry.Application.Proposal.AcceptProposedContractUseCase",
        "Foundry.Application.Proposal.ApproveProposalUseCase",
        "Foundry.Application.Proposal.CancelAutomaticAcceptanceUseCase",
        "Foundry.Application.Proposal.CheckDeliveryUseCase",
        "Foundry.Application.Proposal.CorrectItemUseCase",
        "Foundry.Application.Proposal.DownloadContractLinksUseCase",
        "Foundry.Application.Proposal.DownloadExamplesArchiveUseCase",
        "Foundry.Application.Proposal.DownloadScenarioWorkflowUseCase",
        "Foundry.Application.Proposal.DownloadTrafficContractUseCase",
        "Foundry.Application.Proposal.DownloadTrafficWorkflowUseCase",
        "Foundry.Application.Proposal.EditPullRequestDescriptionUseCase",
        "Foundry.Application.Proposal.ExportDeliveryUseCase",
        "Foundry.Application.Proposal.ListContractChangesUseCase",
        "Foundry.Application.Proposal.ListDecisionsUseCase",
        "Foundry.Application.Proposal.ListDeliveredExamplesUseCase",
        "Foundry.Application.Proposal.ListProposedContractsUseCase",
        "Foundry.Application.Proposal.MergeAutomaticallyUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.PreparePullRequestDescriptionUseCase",
        "Foundry.Application.Proposal.PreviewContractCorrectionUseCase",
        "Foundry.Application.Proposal.PreviewContractUpdateUseCase",
        "Foundry.Application.Proposal.PreviewDeliveryUseCase",
        "Foundry.Application.Proposal.PreviewScenarioWorkflowsUseCase",
        "Foundry.Application.Proposal.PreviewTeamFolderChangeUseCase",
        "Foundry.Application.Proposal.PreviewTrafficContractUseCase",
        "Foundry.Application.Proposal.PreviewTrafficWorkflowsUseCase",
        "Foundry.Application.Proposal.RejectItemUseCase",
        "Foundry.Application.Proposal.RejectProposedContractUseCase",
        "Foundry.Application.Proposal.ReportOperationCoverageUseCase",
        "Foundry.Application.Proposal.ReportScenarioTracesUseCase",
        "Foundry.Application.Proposal.ReportValueNotesUseCase",
        "Foundry.Application.Proposal.RetrieveAutomaticMergeUseCase",
        "Foundry.Application.Proposal.RetrieveOpenedContractCorrectionUseCase",
        "Foundry.Application.Proposal.RetrieveOpenedContractUpdateUseCase",
        "Foundry.Application.Proposal.RetrieveOpenedPullRequestUseCase",
        "Foundry.Application.Proposal.RetrieveOpenedTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.RetrieveProposalUseCase",
        "Foundry.Application.Proposal.RetrieveProposedContractUseCase",
        "Foundry.Application.Proposal.RetrieveSourceContractUseCase",
        "Foundry.Application.Proposal.RetrieveWithdrawalUseCase",
        "Foundry.Application.Proposal.SubmitProposalUseCase",
        "Foundry.Application.Proposal.SummarizeOpenProposalsUseCase",
        "Foundry.Application.Proposal.ValidateEditedValueUseCase",
        "Foundry.Application.TeamSpace.DiscardLearnedValueUseCase",
        "Foundry.Application.TeamSpace.DiscardTeamValueUseCase",
        "Foundry.Application.TeamSpace.FindRepositoryContractsUseCase",
        "Foundry.Application.TeamSpace.ListDictionariesUseCase",
        "Foundry.Application.TeamSpace.ListTeamSkillsUseCase",
        "Foundry.Application.TeamSpace.ReadTeamContextUseCase",
        "Foundry.Application.TeamSpace.RetrieveSpaceSettingsUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamFolderUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamMemoryUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamSettingsUseCase",
        "Foundry.Application.TeamSpace.RetrieveTeamSetupUseCase",
        "Foundry.Application.TeamSpace.SetUpTeamSpaceUseCase",
        "Foundry.Application.Traffic.ImportHarFileUseCase",
        "Foundry.Application.Traffic.ListObservedExchangesUseCase",
        "Foundry.Application.Traffic.SummarizeTrafficReceptionUseCase",
    ];

    public static readonly string[] OverTheParameterBound =
    [
    ];

    /// <summary>The services of Domain, Application and Infrastructure whose constructor still takes more than six parameters, measured (records and dependency-free data types are not counted).</summary>
    public static readonly string[] ConstructorsOverSixParameters =
    [
    ];

    /// <summary>The published shared code that still uses a feature folder (a prefix: the type and its nested types).</summary>
    public static readonly string[] SharedUsingAFeature =
    [
    ];

    /// <summary>The adapters of Infrastructure that still depend on a use case (a type name: its nested types included). Each calls its upstream's published API instead.</summary>
    public static readonly string[] InfrastructureUsingAUseCase =
    [
    ];

    /// <summary>
    /// The adapters of Infrastructure that still reach another context outside its <c>Published</c> namespace (a type name: its nested types included): none measured.
    /// What the rule does not see, listed here until it can: the shared code (<c>Application.Shared</c>) is exempt; a type
    /// of a technical folder that implements no Application port has no context and is not scanned.
    /// </summary>
    public static readonly string[] AdaptersReachingAnotherContext =
    [
    ];

    /// <summary>The types of Application that catch an exception of another feature (a type name: its nested types included), measured.</summary>
    public static readonly string[] CatchingAnotherFeaturesException =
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
    ];

    /// <summary>The use cases that handle a query and hold a port whose members also write (a use case name), measured.</summary>
    public static readonly string[] QueryHandlersHoldingAWritingPort =
    [
    ];

    /// <summary>The application classes that hold a port without being a use case, a handler or a published implementation (a type name), measured.</summary>
    public static readonly string[] ClassesHoldingAPort = [];

    /// <summary>The types of the source that wait for a task (<c>Task.Wait</c>, <c>Result</c>, a <c>GetResult</c> outside an await), measured.</summary>
    public static readonly string[] BlockingOnATask = [];

    /// <summary>The source files that default a cancellation token (<c>CancellationToken.None</c>, a parameter <c>= default</c>), measured.</summary>
    public static readonly string[] DefaultingACancellationToken = [];

    /// <summary>
    /// The public types of Infrastructure, nested ones included, that are not a module (a static <c>*Module</c> class of
    /// <c>IServiceCollection</c> extension methods), measured: no folder is exempt.
    /// </summary>
    public static readonly string[] PublicInfrastructureTypes =
    [
        // The command line's and the Api's own client and settings types, not adapters of a port: they belong to the entry points'
        // support code, to move out of Infrastructure or behind a module.
        "Foundry.Infrastructure.FoundryInstances.CommandFiles",
        "Foundry.Infrastructure.FoundryInstances.FoundryInstance",
        "Foundry.Infrastructure.FoundryInstances.FoundryRefusedException",
        "Foundry.Infrastructure.FoundryInstances.FoundryUnreachableException",
        "Foundry.Infrastructure.HarImport.HarLimits",
        "Foundry.Infrastructure.JsonTrees.JsonTree",
        "Foundry.Infrastructure.Messages.MessageBundle",
        "Foundry.Infrastructure.Messages.MissingMessageException",
        "Foundry.Infrastructure.Settings.FoundryDurations",
        "Foundry.Infrastructure.Settings.FoundrySettings",
    ];
}
