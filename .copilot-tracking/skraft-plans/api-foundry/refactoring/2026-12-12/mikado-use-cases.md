# Mikado: use cases that take no use case

Goal agreed with Sebastien (2026-12-12): no use case calls another use case, and each use case lives in the folder of
its feature; the known gaps of the architecture tests are empty. Ports are defined by their consumer (option B), may
read two contexts, carry no Gateway suffix (Gateway = external) and hold only the methods used.

```mermaid
graph TD
  G((Goal: the architecture tests exclude no use case))
  classDef observed fill:#2e7d32,stroke:#66bb6a
  classDef anticipated fill:#e65100,stroke:#ff9800,stroke-dasharray:5 5
  U["[ ] {U} No use case takes a use case (57)<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Application_use_cases_take_no_other_use_case lists 57 use cases"]
  G --> U
  class U observed
  S["[ ] {S} Shared holds no use case (39) and uses no feature<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Application_shared_uses_no_feature lists ComposeScenarioWorkflows, ComposeTrafficWorkflows, ReportTransitionCoverage, ScenarioFeatureReader, WorkflowViewBuilder"]
  G --> S
  class S observed
  F["[ ] {F} PipelineGeneration uses no other feature<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:59: Application_features_use_no_other_feature_but_shared lists RunPipelineGenerationUseCase, PipelineGenerationViewModel (Design, Proposal)"]
  G --> F
  class F observed
  P["[ ] {P} Use cases take at most 5 parameters (18)<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:82: Application_use_cases_take_at_most_five_parameters lists 18 use cases"]
  G --> P
  class P observed
  D["[ ] {D} Domain TeamContext uses no TeamSpace type<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:102: Domain_contexts_use_no_other_context lists TeamDictionary, DictionaryText, MemoryFiles, MemoryField and 3 exceptions"]
  G --> D
  class D observed
  A["[ ] {A} No Infrastructure type depends on a use case, but the DI registration (*Services)<br/>discovered: owner rule 2026-12-13 (use cases independent, directly or not)<br/>error: no architecture test yet; 24 adapters on main call a use case (inventory sent 2026-12-13)"]
  G --> A
  class A observed
  U1["[x] {U1} Port for repository owners: ApiOwnership, ApiChangeRights, MergeEligibility, OwnedAudits take IdentifyRepositoryOwner<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U1
  class U1 observed
  U2["[x] {U2} Port for declared contract files: ListTeamContracts, RetrieveTeamContract, OwnedAudits take RetrieveDeclaredContractFiles<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U2
  class U2 observed
  U3["[x] {U3} Port for observed traffic in Design: TrafficFlows, PathPatterns, TrafficCandidates, ListDictionaryProposals take ListObservedExchanges, RetrieveTrafficMappings, RetrieveObservationWindow<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U3
  class U3 observed
  U4["[x] {U4} Port for team contracts in Design and ContractAudits: TrafficFlows, PathPatterns, ListServedHosts, AuditContracts, ListContractSources take ListTeamContracts<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U4
  class U4 observed
  U5["[x] {U5} Ports for team settings: Generate*, ListAiEngines, ListAlgorithms, ScenarioLinks, PathPatterns, ListDictionaryProposals, DiscardObservedValue, TeamRulesets, OwnedAudits, ListContractSources take Team context use cases<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U5
  class U5 observed
  U6["[x] {U6} Port for submitting a proposal: GenerateExamples, GenerateExamplesFromScenarios, GenerateArazzoExamples, ProposeTrafficExamples take SubmitProposal<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U6
  class U6 observed
  U7["[ ] {U7} Ports for contract governance: Proposal Open/Preview*PullRequest, CorrectContract, ProjectCatalogue, AuditImportedContract, ListContractSources take CorrectContract, UpdateContractToTraffic, ClassifyCompatibility, RetrieveContractAudit, AuditImportedContract, IdentifyContractVersion, RetrieveImportedContractText<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U7
  class U7 observed
  U8["[ ] {U8} Ports for Design published to Proposal and Catalogue: Preview/Download*Workflows, ProposeImportedApiExamples, ProposeRepositoryContractExamples, ProjectCatalogue take Compose*Workflows, ProposeContractLinks, RetrieveImportedContract, RetrieveRepositoryContract, RetrieveTeamContract<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U8
  class U8 observed
  U9["[ ] {U9} Intra-feature chains become a shared service of the feature: ListPathPatterns, ListFieldDivergences, MeasureContractCoverage, GenerateExamples, GenerateExamplesFromScenarios, ProposeContractExamples, PreviewScenarioWorkflows, ListDictionaryProposals, RememberCorrection taken by another use case of the same feature<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U9
  class U9 observed
  S -.requires.-> U4
  S -.requires.-> U7
  S -.requires.-> U8
  U1a["[x] {U1a} SharedKernel ApiOwner.OfImporter(bound teams, unlinked bound teams) holds the Unknown rule; ApiOwnership.Owned calls it. Files: src/Foundry.Domain/SharedKernel/ValueObjects/ApiOwner.cs, src/Foundry.Application/Shared/Design/ApiOwnership.cs. test: harness + unit test of ApiOwner.OfImporter in tests/Foundry.UnitTest<br/>discovered: 560b3c5<br/>error: src/Foundry.Application/Shared/Design/ApiOwnership.cs:24: the Unknown rule (ApiOwner.Unknown when only unlinked repositories are bound) sits in the component, decision 7"]
  U1 --> U1a
  U1b["[x] {U1b} Port Application/Shared/Design/IRepositoryOwners: ApiOwner OwnerOf(RepositoryName? repository); adapter Infrastructure/Design/TeamRepositoryOwners asks IdentifyRepositoryOwnerUseCase; ApiOwnership(IMicrocksContractsGateway, IRepositoryOwners); ProposeRepositoryContractExamplesUseCase takes the port; DI in Infrastructure/Design. Drops ListImportedApis, ListAuditRules from UseCaseKnownGaps when they stop reaching. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ApiOwnership takes IdentifyRepositoryOwnerUseCase (src/Foundry.Application/Shared/Design/ApiOwnership.cs:10), ProposeRepositoryContractExamplesUseCase.cs:14"]
  U1 --> U1b
  U1c["[x] {U1c} Port Application/Proposal/IRepositoryOwners: ApiOwner OwnerOf(RepositoryName repository); adapter Infrastructure/Proposals/TeamRepositoryOwners asks IdentifyRepositoryOwnerUseCase; MergeEligibility, OpenPullRequestUseCase (3 constructors), OpenTeamFolderPullRequestUseCase take it. test: harness + Foundry.UnitTest Proposal features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: MergeEligibility.cs:19, OpenPullRequestUseCase.cs:33, OpenTeamFolderPullRequestUseCase.cs:16 take IdentifyRepositoryOwnerUseCase"]
  U1 --> U1c
  U2a["[x] {U2a} Port Application/Shared/Design/IDeclaredContractFiles: DeclaredContractFiles? Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveDeclaredContractFilesUseCase; ListTeamContractsUseCase and RetrieveTeamContractUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ListTeamContractsUseCase.cs:15, RetrieveTeamContractUseCase.cs:19 take RetrieveDeclaredContractFilesUseCase"]
  U2 --> U2a
  U2b["[x] {U2b} Port Application/Shared/ContractAudits/IDeclaredRepositories: RepositoryName? DeclaredBy(TeamSpaceId); adapter Infrastructure/ContractAudits asks RetrieveDeclaredContractFilesUseCase; OwnedAudits takes it (only .Repository is read). test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: OwnedAudits.cs:15 takes RetrieveDeclaredContractFilesUseCase"]
  U2 --> U2b
  U3a["[x] {U3a} Port Application/Design/IObservedExchanges with only the methods Design uses (List, ReceivedAfter, OldestKept, TeamSpaces as used); adapter Infrastructure/Design asks ListObservedExchangesUseCase; TrafficCandidates, TrafficCalls, PathPatterns, BindTrafficFlows, ConsolidateTrafficContract, CountObservedTraffic, ListDictionaryProposals, ListFieldDivergences, MeasureContractCoverage take it. test: harness + Design Gherkin features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: TrafficCalls.cs:17, TrafficCandidates.cs:21, BindTrafficFlowsUseCase.cs:17, ListFieldDivergencesUseCase.cs:18, CountObservedTrafficUseCase.cs:65 take ListObservedExchangesUseCase"]
  U3 --> U3a
  U3b["[x] {U3b} Port Application/Design/IObservationWindows: ObservationWindow Of(TeamSpaceId); adapter asks RetrieveObservationWindowUseCase; MeasureContractCoverageUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: MeasureContractCoverageUseCase takes RetrieveObservationWindowUseCase"]
  U3 --> U3b
  U3c["[x] {U3c} Port Application/Design/ITrafficMappings: MappedFlows Of(TeamSpaceId); adapter asks RetrieveTrafficMappingsUseCase; TrafficFlows takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: TrafficFlows.cs:29 takes RetrieveTrafficMappingsUseCase"]
  U3 --> U3c
  U4a["[x] {U4a} Port Application/ContractAudits/ITeamContracts: TeamContracts Of(TeamSpaceId); adapter Infrastructure/ContractAudits asks ListTeamContractsUseCase; AuditContractsUseCase and ListContractSourcesUseCase take it. test: harness + ContractAudits features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: AuditContractsUseCase.cs:18, ListContractSourcesUseCase.cs:19 take ListTeamContractsUseCase"]
  U4 --> U4a
  U4b["[x] {U4b} Component Design TeamContractSources (git mv the body of ListTeamContractsUseCase, case H); ListTeamContractsUseCase becomes the thin published query over it; TrafficFlows, PathPatterns, TeamRestContracts, ListServedHostsUseCase take TeamContractSources. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: TrafficFlows.cs:26, PathPatterns.cs:26, TeamRestContracts.cs:11, ListServedHostsUseCase.cs:13 take ListTeamContractsUseCase"]
  U4 --> U4b
  U5a["[x] {U5a} Port Application/Design/IAiChoices: AiChoice Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveAiChoiceUseCase; ListAiEnginesUseCase, AiGapFilling, GenerateExamplesUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ListAiEnginesUseCase, AiGapFilling, GenerateExamplesUseCase take RetrieveAiChoiceUseCase"]
  U5 --> U5a
  U5b["[x] {U5b} Port Application/Design/ITeamSkills: Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveTeamSkillsUseCase; AiGapFilling, GenerateExamplesUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: AiGapFilling, GenerateExamplesUseCase take RetrieveTeamSkillsUseCase"]
  U5 --> U5b
  U5c["[x] {U5c} Port Application/Design/IDisabledAlgorithms: Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveDisabledAlgorithmsUseCase; ListAlgorithmsUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ListAlgorithmsUseCase take RetrieveDisabledAlgorithmsUseCase"]
  U5 --> U5c
  U5d["[x] {U5d} Port Application/Design/IGenerationSettings: GenerationSettings Of(TeamSpaceId) and GenerationSettings? IfSeeded(TeamSpaceId); adapter Infrastructure/Design asks RetrieveGenerationSettingsUseCase; GenerateExamples, GenerateExamplesFromScenarios, GenerateArazzoExamples, ProposeTrafficExamples take it; RunPipelineGenerationUseCase takes an IGenerationSettings constructor parameter instead of new RetrieveGenerationSettingsUseCase (Foundry.Cli GenerationPipeline wires the adapter; its pipeline steps follow). test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: GenerateExamples, GenerateExamplesFromScenarios, GenerateArazzoExamples, ProposeTrafficExamples take RetrieveGenerationSettingsUseCase"]
  U5 --> U5d
  U5e["[x] {U5e} Port Application/Design/IGherkinMappings: MappedScenarios Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveGherkinMappingsUseCase; ScenarioLinks take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ScenarioLinks take RetrieveGherkinMappingsUseCase"]
  U5 --> U5e
  U5f["[x] {U5f} Port Application/Design/ITeamDictionaries: Of(TeamSpaceId); adapter Infrastructure/Design asks RetrieveTeamDictionariesUseCase; PathPatterns, ListDictionaryProposalsUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: PathPatterns, ListDictionaryProposalsUseCase take RetrieveTeamDictionariesUseCase"]
  U5 --> U5f
  U5g["[x] {U5g} Port Application/Design/ITeamValueDiscards: Discarded(TeamSpaceId) and Discard(TeamSpaceId, value) (case C); adapter Infrastructure/Design asks RetrieveDiscardedValuesUseCase and DiscardTeamValueUseCase; ListDictionaryProposalsUseCase, DiscardObservedValueUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ListDictionaryProposalsUseCase, DiscardObservedValueUseCase take RetrieveDiscardedValuesUseCase and DiscardTeamValueUseCase"]
  U5 --> U5g
  U5h["[x] {U5h} Port Application/Shared/ContractAudits/IAuditRuleChoices: AuditRuleChoices Of(TeamSpaceId); adapter asks RetrieveAuditRuleChoicesUseCase; TeamRulesets takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Shared/ContractAudits/TeamRulesets.cs:14 takes RetrieveAuditRuleChoicesUseCase"]
  U5 --> U5h
  U5i["[x] {U5i} Port Application/Shared/ContractAudits/IPrimarySources: Of(TeamSpaceId); adapter asks RetrievePrimarySourceUseCase; OwnedAudits and ListContractSourcesUseCase take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: OwnedAudits.cs:16, ListContractSourcesUseCase.cs:21 take RetrievePrimarySourceUseCase"]
  U5 --> U5i
  U6a["[x] {U6a} Port Application/Design/IProposalSubmissions: void Submit(...) with the arguments SubmitProposalUseCase takes today, command style; adapter Infrastructure/Design asks SubmitProposalUseCase; GenerateExamples, GenerateExamplesFromScenarios, GenerateArazzoExamples, ProposeTrafficExamples take it; RunPipelineGenerationUseCase takes an IProposalSubmissions constructor parameter instead of new SubmitProposalUseCase (Foundry.Cli GenerationPipeline wires the adapter; its pipeline steps follow). test: harness + Design generation features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: GenerateExamplesUseCase, GenerateExamplesFromScenariosUseCase, GenerateArazzoExamplesUseCase, ProposeTrafficExamplesUseCase take SubmitProposalUseCase"]
  U6 --> U6a
  U7a["[ ] {U7a} Port Application/Proposal/IContractCompatibility: Classify(...) as used; adapter asks ClassifyCompatibilityUseCase; ContractCorrections, Open/Preview ContractCorrection and ContractUpdate use cases take it. Same port in Application/ContractAudits for ListContractSourcesUseCase and in Application/Catalogue for ProposedVersionComparer. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Proposal/ContractCorrections.cs:14, ListContractSourcesUseCase.cs:22, ProposedVersionComparer take ClassifyCompatibilityUseCase"]
  U7 --> U7a
  U7b["[ ] {U7b} Ports Application/Proposal/IContractCorrections (Correct) and IContractUpdates (UpdateToTraffic); adapters ask CorrectContractUseCase and UpdateContractToTrafficUseCase; OpenContractCorrectionPullRequest, PreviewContractCorrection, OpenContractUpdatePullRequest, PreviewContractUpdate take them. test: harness + Proposal contract features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Proposal Open/Preview ContractCorrection and ContractUpdate take CorrectContractUseCase, UpdateContractToTrafficUseCase"]
  U7 --> U7b
  U7c["[ ] {U7c} Case H: port Application/Shared/Contract/ITeamContracts (TeamContract of a team, read through RetrieveTeamContractUseCase) plus CorrectContract reads the audit through component OwnedAudits instead of RetrieveContractAuditUseCase; CorrectContractUseCase and UpdateContractToTrafficUseCase take them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectContractUseCase takes RetrieveContractAuditUseCase, RetrieveTeamContractUseCase; UpdateContractToTrafficUseCase.cs:19 takes RetrieveTeamContractUseCase"]
  U7 --> U7c
  U7d["[ ] {U7d} Port Application/Shared/ContractAudits/IImportedContractTexts: Of(api); adapter asks RetrieveImportedContractTextUseCase; AuditImportedContractUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: AuditImportedContractUseCase.cs:24 takes RetrieveImportedContractTextUseCase"]
  U7 --> U7d
  U7e["[ ] {U7e} Catalogue ports: ICatalogueAudits (AuditImportedContract), IContractVersions (IdentifyContractVersion), IImportedContracts (RetrieveImportedContract); adapters in Infrastructure/Catalogue; ProjectCatalogueUseCase and ProposedVersionComparer take them. test: harness + Catalogue features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProjectCatalogueUseCase takes AuditImportedContractUseCase, IdentifyContractVersionUseCase, RetrieveImportedContractUseCase, ClassifyCompatibilityUseCase"]
  U7 --> U7e
  U8a["[ ] {U8a} Case F: port Application/Proposal/IWorkflowComposition: Scenario(...) and Traffic(...) as used; adapter Infrastructure/Proposals asks ComposeScenarioWorkflowsUseCase and ComposeTrafficWorkflowsUseCase; Preview/Download Scenario and Traffic workflow use cases take it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DownloadScenarioWorkflowUseCase.cs:12, PreviewTrafficWorkflowsUseCase.cs:14, DownloadTrafficWorkflowUseCase.cs:12, PreviewScenarioWorkflowsUseCase take Compose*WorkflowsUseCase"]
  U8 --> U8a
  U8b["[ ] {U8b} Case F: port Application/Proposal/IContractLinkProposals: Propose(...) as used; adapter asks ProposeContractLinksUseCase; PreviewScenarioWorkflowsUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: PreviewScenarioWorkflowsUseCase takes ProposeContractLinksUseCase"]
  U8 --> U8b
  U8c["[ ] {U8c} Case F: ContractLinksPatch and WorkflowDelivery git mv to Domain.Proposal (Object Calisthenics); component Proposal PreviewedWorkflow; PreviewScenarioWorkflowsUseCase and DownloadContractLinksUseCase take PreviewedWorkflow. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DownloadContractLinksUseCase.cs:8 takes PreviewScenarioWorkflowsUseCase"]
  U8 --> U8c
  U8d["[ ] {U8d} Port Application/Design/IImportedContracts: Of(api) as used; adapter asks RetrieveImportedContractUseCase; ProposeImportedApiExamplesUseCase takes it. Component Design ImportedContracts shared by RetrieveImportedContractUseCase and RetrieveChangeableImportedContractUseCase. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeImportedApiExamplesUseCase, RetrieveChangeableImportedContractUseCase take RetrieveImportedContractUseCase"]
  U8 --> U8d
  U8e["[ ] {U8e} Component Design RepositoryContracts from RetrieveRepositoryContractUseCase; ProposeRepositoryContractExamplesUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeRepositoryContractExamplesUseCase takes RetrieveRepositoryContractUseCase"]
  U8 --> U8e
  U9a["[x] {U9a} Case A: Domain.Design PathDecisions carries the already decided and repetition rules; component PathPatterns serves the precondition; ConfirmPathPatternUseCase, CorrectPathPatternUseCase, PathDecisionRecorder take PathPatterns, not ListPathPatternsUseCase. test: harness + path pattern features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ConfirmPathPatternUseCase.cs:14, CorrectPathPatternUseCase.cs:15, PathDecisionRecorder.cs:12 take ListPathPatternsUseCase"]
  U9 --> U9a
  U9b["[ ] {U9b} Case B (refined 2026-12-13, the first wording named types that do not exist): RetrieveContractDeparturesUseCase splits the undocumented operations into additions and left out (pattern only proposed) by a Domain.Design rule on PatternStatus, read from the ContractCoverage component of U9d, instead of comparing the view model string proposed; DivergenceDecisions already carries the already decided and repetition rules (On, Repeats) and is left as is; DivergenceDecisionsBound stays the Infrastructure configuration handed to the journal. test: harness + a unit test of the domain rule<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DecideDivergenceUseCase takes ListFieldDivergencesUseCase and DivergenceDecisionsBound, decision 5"]
  U9 --> U9b
  U9c["[ ] {U9c} Case B: component Design FieldDivergences from ListFieldDivergencesUseCase, and FollowedDivergences on domain types without reparsing the view model; DecideDivergence, ListDivergenceFollowUps, ProposeMicrocksTest, RetrieveContractDepartures take them. test: harness + divergence features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeMicrocksTestUseCase.cs:11, FollowedDivergences, ListDivergenceFollowUpsUseCase, RetrieveContractDeparturesUseCase take ListFieldDivergencesUseCase"]
  U9 --> U9c
  U9d["[x] {U9d} Case B: component Design ContractCoverage from MeasureContractCoverageUseCase; RetrieveContractDeparturesUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: RetrieveContractDeparturesUseCase takes MeasureContractCoverageUseCase"]
  U9 --> U9d
  U9e["[ ] {U9e} Case C: component Design TeamDictionaryProposals from ListDictionaryProposalsUseCase; DiscardObservedValueUseCase takes it and ITeamValueDiscards. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DiscardObservedValueUseCase.cs:11 takes ListDictionaryProposalsUseCase"]
  U9 --> U9e
  U9f["[ ] {U9f} Case D: components Design ExampleGeneration (from GenerateExamplesUseCase) and ScenarioExampleGeneration (from GenerateExamplesFromScenariosUseCase); ProposeContractExamples, ProposeImportedApiExamples, ProposeScenarioExamples take them; adapt Only_the_Propose_use_cases_run_the_example_generation to ExampleGeneration. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeContractExamplesUseCase.cs:10, ProposeScenarioExamplesUseCase.cs:11, ProposeImportedApiExamplesUseCase take Generate*UseCase"]
  U9 --> U9f
  U9g["[ ] {U9g} Case E: project src/Foundry.SharedKernel.Events, no dependency: IDomainEvent, IDomainEventHandler of T, IDomainEventPublisher; in Foundry.slnx; Infrastructure InProcessDomainEventPublisher, explicit DI registration, no reflection (AOT), a failing handler is logged and the command is not undone; architecture rules accept the project. test: harness + scripts/aot-check.sh<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectItemUseCase.cs:28 takes RememberCorrectionUseCase, decision 6 needs a domain event dispatcher"]
  U9 --> U9g
  U9h["[ ] {U9h} Case E: Proposal aggregate correction method returns ProposalItemDecided; CorrectItemUseCase publishes it after commit through IDomainEventPublisher; a TeamSpace handler remembers the correction; CorrectItemUseCase no longer takes RememberCorrectionUseCase. test: harness + correction features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectItemUseCase.cs:28 takes RememberCorrectionUseCase"]
  U9 --> U9h
  S1["[ ] {S1} git mv every use case of Application/Shared/TeamContext to Application/TeamSpace/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/TeamContext, needs U1 U2 U5 U9"]
  S --> S1
  S2["[ ] {S2} git mv every use case of Application/Shared/Traffic to Application/Traffic/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Traffic, needs U3"]
  S --> S2
  S3["[ ] {S3} git mv every use case of Application/Shared/Design to Application/Design/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Design, needs U4 U8 U7"]
  S --> S3
  S4["[ ] {S4} git mv every use case of Application/Shared/ContractAudits to Application/ContractAudits/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/ContractAudits, needs U7"]
  S --> S4
  S5["[ ] {S5} git mv every use case of Application/Shared/Contract to Application/Contract (new feature folder beside Domain.Contract)/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Contract, needs U7"]
  S --> S5
  S6["[ ] {S6} git mv every use case of Application/Shared/Proposal/SubmitProposal to Application/Proposal/<UseCase>/; records, queries and answers stay in Shared; adapters of Infrastructure follow the namespace. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Proposal/SubmitProposal, needs U6"]
  S --> S6
  S7["[ ] {S7} ComposeScenarioWorkflows, ComposeTrafficWorkflows, ReportTransitionCoverage, ScenarioFeatureReader, WorkflowViewBuilder git mv to Application/Design; SharedUsingAFeature empty. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Application_shared_uses_no_feature lists ComposeScenarioWorkflows, ComposeTrafficWorkflows, ReportTransitionCoverage, ScenarioFeatureReader, WorkflowViewBuilder"]
  S --> S7
  F1["[ ] {F1} Last wave: PipelineGeneration ports IPipelineDesign and IPipelineDelivery (consumer defined) and its own view model rows instead of Design and Proposal view models; adapters ask the published use cases; remove the PipelineGeneration exceptions of Application_features_use_no_other_feature_but_shared. test: harness + foundry generate CLI tests<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:59: RunPipelineGenerationUseCase, PipelineGenerationViewModel use Design and Proposal"]
  F --> F1
  P1["[ ] {P1} Last wave: rerun Application_use_cases_take_at_most_five_parameters after U and S; split each remaining use case (expected: Proposal Open*PullRequest, Preview Contract*, AcceptAutomatically, CancelAutomaticAcceptance, RunPipelineGeneration) by a component or a consumer port. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:82: 18 use cases over the bound of 5 parameters"]
  P --> P1
  P2["[ ] {P2} Last wave: architecture test Constructors take at most 6 parameters for every class of Application, Domain and Infrastructure, with its counter-example; measured gaps listed as known gaps to empty or fixed when few; rule added to the Use case rules section of AGENTS.md. test: harness<br/>discovered: owner rule 2026-12-13<br/>error: no architecture test bounds constructors outside use cases"]
  P --> P2
  A1["[ ] {A1} Waits for the owner's target (upstream published reading component or domain service instead of an adapter calling a use case); then the architecture test with its counter-example, and each adapter of the inventory rewired. test: harness<br/>discovered: owner rule 2026-12-13<br/>error: blocked on the owner's decision"]
  A --> A1
  D1["[ ] {D1} Last wave: git mv DictionaryName and DictionaryNames from Domain.TeamSpace to Domain.TeamContext; remove the TeamContext, TeamSpace exception. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:102: TeamContext uses TeamSpace.DictionaryName(s)"]
  D --> D1
  class U1a,U1b,U1c,U2a,U2b,U3a,U3b,U3c,U4a,U4b,U5a,U5b,U5c,U5d,U5e,U5f,U5g,U5h,U5i,U6a,U7a,U7b,U7c,U7d,U7e,U8a,U8b,U8c,U8d,U8e,U9a,U9b,U9c,U9d,U9e,U9f,U9g,U9h,S1,S2,S3,S4,S5,S6,S7,F1,P1,D1,P2,A1 observed
  S1 -.requires.-> U1
  S1 -.requires.-> U2
  S1 -.requires.-> U5
  S1 -.requires.-> U9
  S2 -.requires.-> U3
  S3 -.requires.-> U4
  S3 -.requires.-> U7
  S3 -.requires.-> U8
  S4 -.requires.-> U7
  S5 -.requires.-> U7
  S6 -.requires.-> U6
  S7 -.requires.-> U8
  U4b -.requires.-> U4a
  U9e -.requires.-> U5g
  U9c -.requires.-> U9b
  U9b -.requires.-> U9d
  U8c -.requires.-> U8b
  U9h -.requires.-> U9g
  U1b -.requires.-> U1a
  F1 -.requires.-> S
  P1 -.requires.-> U
  P1 -.requires.-> S
  D1 -.requires.-> S1
  %% harness: dotnet build Foundry.slnx -c Release; dotnet test --project tests/Foundry.UnitTest -c Release; dotnet test --project tests/Foundry.IntegrationTest -c Release (Docker); each leaf removes from UseCaseKnownGaps the entries that stop breaking (Known_gaps_all_still_break_their_rule)
  %% no-golden-master: the Gherkin suites, the unit tests and the architecture tests are the harness (all green on main)
```
