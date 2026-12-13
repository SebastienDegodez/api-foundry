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
        "Foundry.Application.ContractAudits.ListContractSourcesUseCase",
        "Foundry.Application.Design.DecideDivergenceUseCase",
        "Foundry.Application.Design.DiscardObservedValueUseCase",
        "Foundry.Application.Design.ListDivergenceFollowUpsUseCase",
        "Foundry.Application.Design.ProposeContractExamplesUseCase",
        "Foundry.Application.Design.ProposeImportedApiExamplesUseCase",
        "Foundry.Application.Design.ProposeMicrocksTestUseCase",
        "Foundry.Application.Design.ProposeRepositoryContractExamplesUseCase",
        "Foundry.Application.Design.ProposeScenarioExamplesUseCase",
        "Foundry.Application.Design.RetrieveContractDeparturesUseCase",
        "Foundry.Application.PipelineGeneration.RunPipelineGenerationUseCase",
        "Foundry.Application.Proposal.CorrectItemUseCase",
        "Foundry.Application.Proposal.DownloadContractLinksUseCase",
        "Foundry.Application.Proposal.DownloadScenarioWorkflowUseCase",
        "Foundry.Application.Proposal.DownloadTrafficWorkflowUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.PreviewContractCorrectionUseCase",
        "Foundry.Application.Proposal.PreviewContractUpdateUseCase",
        "Foundry.Application.Proposal.PreviewScenarioWorkflowsUseCase",
        "Foundry.Application.Proposal.PreviewTrafficContractUseCase",
        "Foundry.Application.Proposal.PreviewTrafficWorkflowsUseCase",
        "Foundry.Application.Shared.Contract.CorrectContractUseCase",
        "Foundry.Application.Shared.Contract.UpdateContractToTrafficUseCase",
        "Foundry.Application.Shared.ContractAudits.AuditImportedContractUseCase",
        "Foundry.Application.Shared.Design.RetrieveChangeableImportedContractUseCase",
        "Foundry.Application.Shared.TeamContext.RetrieveAutomaticAcceptanceUseCase",
    ];

    public static readonly string[] OverTheParameterBound =
    [
        "Foundry.Application.ContractAudits.AuditContractsUseCase",
        "Foundry.Application.Design.GenerateArazzoExamplesUseCase",
        "Foundry.Application.Design.GenerateExamplesFromScenariosUseCase",
        "Foundry.Application.Design.GenerateExamplesUseCase",
        "Foundry.Application.PipelineGeneration.RunPipelineGenerationUseCase",
        "Foundry.Application.Proposal.AcceptAutomaticallyUseCase",
        "Foundry.Application.Proposal.CancelAutomaticAcceptanceUseCase",
        "Foundry.Application.Proposal.CorrectItemUseCase",
        "Foundry.Application.Proposal.MergeAutomaticallyUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.PreviewContractCorrectionUseCase",
        "Foundry.Application.Proposal.PreviewContractUpdateUseCase",
    ];

    /// <summary>The published shared code that still uses a feature folder (a prefix: the type and its nested types).</summary>
    public static readonly string[] SharedUsingAFeature =
    [
        "Foundry.Application.Shared.Design.ComposeScenarioWorkflowsUseCase",
        "Foundry.Application.Shared.Design.ComposeTrafficWorkflowsUseCase",
        "Foundry.Application.Shared.Design.ReportTransitionCoverageUseCase",
        "Foundry.Application.Shared.Design.ScenarioFeatureReader",
        "Foundry.Application.Shared.Design.WorkflowViewBuilder",
    ];

    /// <summary>The adapters of Infrastructure that still depend on a use case (a type name: its nested types included). Each calls its upstream's published API instead.</summary>
    public static readonly string[] InfrastructureUsingAUseCase =
    [
        "Foundry.Infrastructure.Catalogue.ContractGovernanceAudits",
        "Foundry.Infrastructure.Catalogue.ContractGovernanceCompatibility",
        "Foundry.Infrastructure.Catalogue.ContractGovernanceVersions",
        "Foundry.Infrastructure.Catalogue.ProposalMergedExamples",
        "Foundry.Infrastructure.Catalogue.ProposedApisOfTeamSpaces",
        "Foundry.Infrastructure.Catalogue.PublishedContractTexts",
        "Foundry.Infrastructure.Catalogue.TestDesignImportedContracts",
        "Foundry.Infrastructure.Catalogue.TestDesignTrafficDivergences",
        "Foundry.Infrastructure.ContractAudits.DesignTeamContracts",
        "Foundry.Infrastructure.ContractAudits.TeamAuditRuleChoices",
        "Foundry.Infrastructure.ContractAudits.TeamDeclaredRepositories",
        "Foundry.Infrastructure.ContractAudits.TeamPrimarySources",
        "Foundry.Infrastructure.Design.ObservedTrafficExchanges",
        "Foundry.Infrastructure.Design.ProposalSubmissions",
        "Foundry.Infrastructure.Design.TeamAiChoices",
        "Foundry.Infrastructure.Design.TeamDeclaredContractFiles",
        "Foundry.Infrastructure.Design.TeamDictionaryFiles",
        "Foundry.Infrastructure.Design.TeamDisabledAlgorithms",
        "Foundry.Infrastructure.Design.TeamGenerationSettings",
        "Foundry.Infrastructure.Design.TeamGherkinMappings",
        "Foundry.Infrastructure.Design.TeamRepositoryOwners",
        "Foundry.Infrastructure.Design.TeamSkillFiles",
        "Foundry.Infrastructure.Design.TeamTrafficMappings",
        "Foundry.Infrastructure.Design.TeamValueDiscards",
        "Foundry.Infrastructure.Design.TeamWorkflowInputs",
        "Foundry.Infrastructure.Design.TrafficObservationWindows",
        "Foundry.Infrastructure.Proposals.ProposalRepositoryOwners",
        "Foundry.Infrastructure.Traffic.ContractServedHosts",
    ];

    /// <summary>The types of a feature that reach another feature outside its <c>Published</c> namespace (a type name: its nested types included).</summary>
    public static readonly string[] FeaturesReachingAnotherFeature =
    [
        "Foundry.Application.PipelineGeneration.PipelineGenerationViewModel",
        "Foundry.Application.PipelineGeneration.RunPipelineGenerationUseCase",
    ];

    /// <summary>The types of a <c>Published</c> namespace that break its contract today: none, no published namespace exists yet.</summary>
    public static readonly string[] PublishedBreakingTheirContract =
    [
    ];

    /// <summary>The domain services that reference a port (a type name: nested types included), measured.</summary>
    public static readonly string[] DomainServicesReferencingAPort =
    [
    ];

    /// <summary>The command handlers that break CQS today (a use case name: its command carries no identifier, or it returns a value), measured.</summary>
    public static readonly string[] CommandHandlersBreakingCqs =
    [
        "Foundry.Application.Catalogue.ProjectApiExamplesUseCase",
        "Foundry.Application.Catalogue.ProjectApiOperationsUseCase",
        "Foundry.Application.Catalogue.ProjectCatalogueUseCase",
        "Foundry.Application.Design.ConfirmPathPatternUseCase",
        "Foundry.Application.Design.CorrectPathPatternUseCase",
        "Foundry.Application.Design.CountObservedTrafficUseCase",
        "Foundry.Application.Design.DecideDivergenceUseCase",
        "Foundry.Application.Design.DiscardObservedValueUseCase",
        "Foundry.Application.Design.GenerateArazzoExamplesUseCase",
        "Foundry.Application.Design.GenerateExamplesFromScenariosUseCase",
        "Foundry.Application.Design.GenerateExamplesUseCase",
        "Foundry.Application.Design.ProposeContractExamplesUseCase",
        "Foundry.Application.Design.ProposeImportedApiExamplesUseCase",
        "Foundry.Application.Design.ProposeRepositoryContractExamplesUseCase",
        "Foundry.Application.Design.ProposeScenarioExamplesUseCase",
        "Foundry.Application.Design.ProposeTrafficExamplesUseCase",
        "Foundry.Application.Design.SumTrafficCountsUseCase",
        "Foundry.Application.FirstLaunch.SetUpTeamSpaceUseCase",
        "Foundry.Application.PipelineGeneration.RunPipelineGenerationUseCase",
        "Foundry.Application.Proposal.AcceptProposedContractUseCase",
        "Foundry.Application.Proposal.CancelAutomaticAcceptanceUseCase",
        "Foundry.Application.Proposal.FollowOpenedPullRequestsUseCase",
        "Foundry.Application.Proposal.ForgetExpiredProposalsUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.ReadMicrocksExamplesUseCase",
        "Foundry.Application.Proposal.RejectProposedContractUseCase",
        "Foundry.Application.Shared.Proposal.SubmitProposalUseCase",
        "Foundry.Application.Shared.TeamContext.DiscardTeamValueUseCase",
        "Foundry.Application.Shared.TeamContext.RememberCorrectionUseCase",
        "Foundry.Application.TeamSpace.DiscardLearnedValueUseCase",
    ];

    /// <summary>The application classes that hold a port without being a use case, a handler or a published implementation (a type name), measured.</summary>
    public static readonly string[] ClassesHoldingAPort =
    [
        "Foundry.Application.Catalogue.ProposedVersionComparer",
        "Foundry.Application.Catalogue.RestApiIndicators",
        "Foundry.Application.Design.AiGapFilling",
        "Foundry.Application.Design.ContractCoverage",
        "Foundry.Application.Design.FollowedDivergences",
        "Foundry.Application.Design.PathDecisionRecorder",
        "Foundry.Application.Design.PathPatterns",
        "Foundry.Application.Design.ScenarioLinks",
        "Foundry.Application.Design.TeamRestContracts",
        "Foundry.Application.Design.TrafficCalls",
        "Foundry.Application.Design.TrafficCandidates",
        "Foundry.Application.Design.TrafficFlows",
        "Foundry.Application.Proposal.ContractChangeTrace",
        "Foundry.Application.Proposal.ContractCorrections",
        "Foundry.Application.Proposal.CorrectionPreviews",
        "Foundry.Application.Proposal.CorrectionPullRequests",
        "Foundry.Application.Proposal.DeliveryGate",
        "Foundry.Application.Proposal.ItemDecisions",
        "Foundry.Application.Proposal.MergeEligibility",
        "Foundry.Application.Proposal.ProposedContractDecisions",
        "Foundry.Application.Proposal.PullRequestDescriptions",
        "Foundry.Application.Proposal.PullRequestMarkdown",
        "Foundry.Application.Proposal.PullRequestTrace",
        "Foundry.Application.Proposal.TeamFolderChanges",
        "Foundry.Application.Shared.ContractAudits.OwnedAudits",
        "Foundry.Application.Shared.ContractAudits.TeamRulesets",
        "Foundry.Application.Shared.Design.ApiChangeRights",
        "Foundry.Application.Shared.Design.ApiOwnership",
        "Foundry.Application.Shared.Design.PullRequestContracts",
        "Foundry.Application.Shared.Design.ScenarioFeatureReader",
        "Foundry.Application.Shared.Design.TeamContractSources",
        "Foundry.Application.Shared.Design.WorkflowViewBuilder",
        "Foundry.Application.Shared.TeamContext.RepositoryAccess",
        "Foundry.Application.Shared.TeamContext.RepositoryDeclaration",
        "Foundry.Application.Shared.TeamContext.ReviseTeamFolder",
    ];

    /// <summary>The types of the source that wait for a task (<c>Task.Wait</c>, <c>Result</c>, a <c>GetResult</c> outside an await), measured.</summary>
    public static readonly string[] BlockingOnATask =
    [
        "Foundry.Infrastructure.Ai.CopilotCliEngine",
        "Foundry.Infrastructure.Ai.OpenAiCompatibleEngine",
        "Foundry.Infrastructure.Proposal.FileProposalStore",
        "Foundry.Infrastructure.TeamContext.DeclarationFiles",
    ];

    /// <summary>The source files that default a cancellation token (<c>CancellationToken.None</c>, a parameter <c>= default</c>), measured.</summary>
    public static readonly string[] DefaultingACancellationToken =
    [
        "Foundry.Api/Traffic/OtlpReceiver.cs",
        "Foundry.Infrastructure/Ai/OpenAiCompatibleEngine.cs",
    ];
}
