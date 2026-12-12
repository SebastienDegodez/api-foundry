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
        "Foundry.Application.Catalogue.ProjectCatalogueUseCase",
        "Foundry.Application.ContractAudits.AuditContractsUseCase",
        "Foundry.Application.ContractAudits.ListAuditRulesUseCase",
        "Foundry.Application.ContractAudits.ListContractAuditsUseCase",
        "Foundry.Application.ContractAudits.ListContractSourcesUseCase",
        "Foundry.Application.Design.BindTrafficFlowsUseCase",
        "Foundry.Application.Design.CheckScenarioFileUseCase",
        "Foundry.Application.Design.ConfirmPathPatternUseCase",
        "Foundry.Application.Design.ConsolidateTrafficContractUseCase",
        "Foundry.Application.Design.CorrectPathPatternUseCase",
        "Foundry.Application.Design.CountObservedTrafficUseCase",
        "Foundry.Application.Design.DecideDivergenceUseCase",
        "Foundry.Application.Design.DiscardObservedValueUseCase",
        "Foundry.Application.Design.GenerateArazzoExamplesUseCase",
        "Foundry.Application.Design.GenerateExamplesFromScenariosUseCase",
        "Foundry.Application.Design.GenerateExamplesUseCase",
        "Foundry.Application.Design.ListAiEnginesUseCase",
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
        "Foundry.Application.Design.ReadTrafficCountsUseCase",
        "Foundry.Application.Design.RetrieveContractDeparturesUseCase",
        "Foundry.Application.Design.TraceScenariosUseCase",
        "Foundry.Application.ImportedApis.ListImportedApisUseCase",
        "Foundry.Application.Proposal.CorrectItemUseCase",
        "Foundry.Application.Proposal.DownloadContractLinksUseCase",
        "Foundry.Application.Proposal.DownloadScenarioWorkflowUseCase",
        "Foundry.Application.Proposal.DownloadTrafficWorkflowUseCase",
        "Foundry.Application.Proposal.MergeAutomaticallyUseCase",
        "Foundry.Application.Proposal.OpenContractCorrectionPullRequestUseCase",
        "Foundry.Application.Proposal.OpenContractUpdatePullRequestUseCase",
        "Foundry.Application.Proposal.OpenPullRequestUseCase",
        "Foundry.Application.Proposal.OpenTeamFolderPullRequestUseCase",
        "Foundry.Application.Proposal.PreviewContractCorrectionUseCase",
        "Foundry.Application.Proposal.PreviewContractUpdateUseCase",
        "Foundry.Application.Proposal.PreviewScenarioWorkflowsUseCase",
        "Foundry.Application.Proposal.PreviewTrafficWorkflowsUseCase",
        "Foundry.Application.Shared.Contract.CorrectContractUseCase",
        "Foundry.Application.Shared.Contract.UpdateContractToTrafficUseCase",
        "Foundry.Application.Shared.ContractAudits.AuditImportedContractUseCase",
        "Foundry.Application.Shared.ContractAudits.RetrieveContractAuditUseCase",
        "Foundry.Application.Shared.Design.ComposeScenarioWorkflowsUseCase",
        "Foundry.Application.Shared.Design.ComposeTrafficWorkflowsUseCase",
        "Foundry.Application.Shared.Design.ListServedHostsUseCase",
        "Foundry.Application.Shared.Design.ListTeamContractsUseCase",
        "Foundry.Application.Shared.Design.RetrieveChangeableImportedContractUseCase",
        "Foundry.Application.Shared.Design.RetrieveTeamContractUseCase",
    ];

    public static readonly string[] OverTheParameterBound =
    [
        "Foundry.Application.Catalogue.ProjectCatalogueUseCase",
        "Foundry.Application.ContractAudits.AuditContractsUseCase",
        "Foundry.Application.Design.GenerateArazzoExamplesUseCase",
        "Foundry.Application.Design.GenerateExamplesFromScenariosUseCase",
        "Foundry.Application.Design.GenerateExamplesUseCase",
        "Foundry.Application.Design.MeasureContractCoverageUseCase",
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
        "Foundry.Application.Shared.Design.ListTeamContractsUseCase",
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
}
