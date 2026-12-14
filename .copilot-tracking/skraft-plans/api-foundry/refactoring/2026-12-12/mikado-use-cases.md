# Mikado: use cases that take no use case (replan 2026-12-13)

Goal agreed with Sebastien (2026-12-12), widened by the owner rules of 2026-12-13 (refined: single assembly). A use case
never depends on another, even through an adapter. A context reads another only through its namespace
`Foundry.Application.<Context>.Published` (queries, records, published events; Domain only) and reacts to it only
through a domain event. Logic shared between use cases lives in the Domain, never in an application service. A command
receives its identifier and returns nothing. The architecture tests list no known gap.

Replan conventions: `[x]` with class `obsolete` is abandoned and never merged (the validator knows only done and pending).
The nodes of the replan were found by reading HEAD ab04bc7 of claude/mikado-u9 and the unmerged branch
claude/mikado-use-cases, without a naive run, hence `discovered: ab04bc7`. U9a and U9d stay `[x]` as history; R4 redoes
their components. Plan: replan/plan.md.

```mermaid
graph TD
  G((Goal: each context changes its use cases without breaking another, because contexts meet only through their Published API and domain events, shared logic lives in the domain, and the architecture tests list no known gap))
  classDef observed fill:#2e7d32,stroke:#66bb6a
  classDef anticipated fill:#e65100,stroke:#ff9800,stroke-dasharray:5 5
  classDef obsolete fill:#616161,stroke:#9e9e9e,stroke-dasharray:2 2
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
  A["[ ] {A} No Infrastructure adapter depends on a *UseCase but the composition roots (*Services): a downstream adapter calls the upstream Published API and translates (ACL)<br/>discovered: owner rule 2026-12-13 (use cases independent, directly or not)<br/>error: no architecture test yet; 24 adapters on main call a use case (inventory sent 2026-12-13)"]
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
  U7["[ ] {U7} Contract governance read by Proposal, ContractAudits and Catalogue without a use case: replan 2026-12-13 through Published (C3c, C4a, C4b); U7a to U7e obsolete<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U7
  class U7 observed
  U8["[ ] {U8} Design read by Proposal and Catalogue without a use case: replan 2026-12-13 through Published (C3d, C4c) and the domain (U8c, U8d, U8e); U8a, U8b obsolete<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U8
  class U8 observed
  U9["[ ] {U9} Intra-context chains, rule 2 of 2026-12-13: the shared logic goes to the Domain (entity or value object first, domain service last), the plumbing is duplicated in each use case; an orchestrator too heavy moves to the entry point<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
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
  U7a["[x] {U7a} OBSOLETE 2026-12-13, never merged (64689d5 on claude/mikado-use-cases): adapter ClassifiedCompatibility calls ClassifyCompatibilityUseCase; its Proposal and Catalogue ports are reused by C4a and C4b<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Proposal/ContractCorrections.cs:14, ListContractSourcesUseCase.cs:22, ProposedVersionComparer take ClassifyCompatibilityUseCase"]
  U7 --> U7a
  U7b["[x] {U7b} OBSOLETE 2026-12-13, never merged (fe7ce5f): adapters GovernedCorrections and GovernedUpdates call use cases; ports IContractCorrections and IContractUpdates reused by C4b<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: Proposal Open/Preview ContractCorrection and ContractUpdate take CorrectContractUseCase, UpdateContractToTrafficUseCase"]
  U7 --> U7b
  U7c["[x] {U7c} OBSOLETE 2026-12-13, never merged (b0ca5d5): adapter RetrievedTeamContracts calls RetrieveTeamContractUseCase; port ITeamContracts reused by C3c<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectContractUseCase takes RetrieveContractAuditUseCase, RetrieveTeamContractUseCase; UpdateContractToTrafficUseCase.cs:19 takes RetrieveTeamContractUseCase"]
  U7 --> U7c
  U7d["[x] {U7d} OBSOLETE 2026-12-13, never merged (f2d5ac2): adapter RetrievedImportedContractTexts calls a use case; port IImportedContractTexts reused by C3c<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: AuditImportedContractUseCase.cs:24 takes RetrieveImportedContractTextUseCase"]
  U7 --> U7d
  U7e["[x] {U7e} OBSOLETE 2026-12-13, never attempted: Catalogue adapters would call use cases; replaced by C4a<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProjectCatalogueUseCase takes AuditImportedContractUseCase, IdentifyContractVersionUseCase, RetrieveImportedContractUseCase, ClassifyCompatibilityUseCase"]
  U7 --> U7e
  U8a["[x] {U8a} OBSOLETE 2026-12-13, never merged (347f593): adapter DesignWorkflowComposition calls Compose*WorkflowsUseCase; port IWorkflowComposition reused by C3d<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DownloadScenarioWorkflowUseCase.cs:12, PreviewTrafficWorkflowsUseCase.cs:14, DownloadTrafficWorkflowUseCase.cs:12, PreviewScenarioWorkflowsUseCase take Compose*WorkflowsUseCase"]
  U8 --> U8a
  U8b["[x] {U8b} OBSOLETE 2026-12-13, never merged (817b507): adapter ContractAuditLinkProposals calls ProposeContractLinksUseCase; port IContractLinkProposals reused by C4c<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: PreviewScenarioWorkflowsUseCase takes ProposeContractLinksUseCase"]
  U8 --> U8b
  U8c["[ ] {U8c} Case F, rule 2: ContractLinksPatch, WorkflowDelivery, ArazzoWorkflow, WorkflowBuild and ContractLinksOutdatedException git mv to Domain.Proposal (salvage only the Domain files of a767d253); no PreviewedWorkflow component: PreviewScenarioWorkflows and DownloadContractLinks each read their ports and call the domain. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DownloadContractLinksUseCase.cs:8 takes PreviewScenarioWorkflowsUseCase"]
  U8 --> U8c
  U8d["[x] {U8d} Rule 2: no ImportedContracts component (none existed); the rule of an imported contract goes to Domain.Design: ContractDocument.OfImported, with ImportedApiNotFoundException moved to Domain.Design/Exceptions (Application cannot be thrown from the domain); RetrieveImportedContract, RetrieveChangeableImportedContract and ProposeImportedApiExamples each read IMicrocksContractsGateway (plumbing duplicated). test: harness<br/>revised 2026-12-14: the rule sits on the value ContractDocument, not on a new domain type; the exception move is the deviation needed for the domain to refuse it<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeImportedApiExamplesUseCase, RetrieveChangeableImportedContractUseCase take RetrieveImportedContractUseCase"]
  U8 --> U8d
  U8e["[x] {U8e} Rule 2: no RepositoryContracts component; ProposeRepositoryContractExamplesUseCase reads IRepositoryContractsGateway and ITeamRepositoryReads itself and the repository rule goes to Domain.Design. test: harness<br/>revised 2026-12-14: the rule is ContractDocument.OfRepository, RepositoryContractNotFoundException moved to Domain.Design/Exceptions; RetrieveRepositoryContract stays (Api calls it, §10). Deviation: the constructor of ProposeRepositoryContractExamples grows from 3 to 4 parameters (the reach read needs its own port; no shared port carries it); no gap removed, TakingAUseCase still lists it for ProposeContractExamples<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeRepositoryContractExamplesUseCase takes RetrieveRepositoryContractUseCase"]
  U8 --> U8e
  U9a["[x] {U9a} Case A: Domain.Design PathDecisions carries the already decided and repetition rules; component PathPatterns serves the precondition; ConfirmPathPatternUseCase, CorrectPathPatternUseCase, PathDecisionRecorder take PathPatterns, not ListPathPatternsUseCase. test: harness + path pattern features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ConfirmPathPatternUseCase.cs:14, CorrectPathPatternUseCase.cs:15, PathDecisionRecorder.cs:12 take ListPathPatternsUseCase"]
  U9 --> U9a
  U9b["[x] {U9b} Case B (refined 2026-12-13, the first wording named types that do not exist): RetrieveContractDeparturesUseCase splits the undocumented operations into additions and left out (pattern only proposed) by a Domain.Design rule on PatternStatus, read from the ContractCoverage component of U9d, instead of comparing the view model string proposed; DivergenceDecisions already carries the already decided and repetition rules (On, Repeats) and is left as is; DivergenceDecisionsBound stays the Infrastructure configuration handed to the journal. test: harness + a unit test of the domain rule<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DecideDivergenceUseCase takes ListFieldDivergencesUseCase and DivergenceDecisionsBound, decision 5"]
  U9 --> U9b
  U9c["[x] {U9c} Rewritten for rule 2 (src/AGENTS.md section 2: the FieldDivergences component is forbidden): done when R7a, R7b and R7c are done<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeMicrocksTestUseCase.cs:11, FollowedDivergences, ListDivergenceFollowUpsUseCase, RetrieveContractDeparturesUseCase take ListFieldDivergencesUseCase"]
  U9 --> U9c
  U9d["[x] {U9d} Case B: component Design ContractCoverage from MeasureContractCoverageUseCase; RetrieveContractDeparturesUseCase takes it. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: RetrieveContractDeparturesUseCase takes MeasureContractCoverageUseCase"]
  U9 --> U9d
  U9e["[x] {U9e} Rewritten for rule 2: value object Domain.Design DictionaryProposals built from the exchanges, the team dictionaries and the discarded values; ListDictionaryProposals and DiscardObservedValue each read the three ports and build it. test: harness + unit test<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: DiscardObservedValueUseCase.cs:11 takes ListDictionaryProposalsUseCase<br/>revised during the leaf: DictionaryProposals already existed as the Domain.Design value object, so only DiscardObservedValueUseCase changed: it takes the three ports (IObservedExchanges, ITeamDictionaries, ITeamValueDiscards) and builds the proposals itself, like ListDictionaryProposalsUseCase; the unit test of the value (DictionaryProposalsTests) already covers it; no HTTP change, the command already returns nothing"]
  U9 --> U9e
  U9f1["[x] {U9f1} Option A (planner, 2026-12-14): one read-only sources port IExampleGenerationSources (its reads: IExampleGenerationReads for settings, contract, draws, catalogue and the pure writer; IExampleOwnershipReads for the owners and the repository and Microcks reads), IExampleGapFilling for the AI gap filling (its journal, outputs and log are writes, so a parameter), internal static ExampleGenerations (the generation, takes ports as arguments). GenerateExamplesUseCase deleted (§10): ProposeContract, ProposeImportedApi and ProposeRepositoryContract take (sources, gaps, submissions), 3 parameters each (were 2, 3, 4); RunPipelineGeneration (10 to 7 parameters) calls ExampleGenerations. Gap filling without AI is NoExampleGapFilling (the designer alone), the AI one is the Infrastructure adapter AiExampleGapFilling over AiGapFilling (now public). The architecture rule Only_the_Propose_use_cases_run_the_example_generation now targets ExampleGenerations; its counter-example is unchanged. ProposeContractExamples now resolves the forge and Microcks adapters at start-up through ExampleOwnershipReads, so a bad forge setting fails the start. test: harness + generation features + Api tests. Known gaps: ProposeScenario and GenerateExamplesFromScenarios (U9f2).<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeContractExamplesUseCase.cs:10, ProposeRepositoryContractExamplesUseCase.cs:10, ProposeImportedApiExamplesUseCase.cs:10 take Generate*UseCase"]
  U9 --> U9f1
  U9f2["[x] {U9f2} Option A, second half: ProposeScenarioExamples and GenerateExamplesFromScenarios take one port IScenarioExampleSources that extends IExampleGenerationSources with the scenario link reads (no second sources port); RunPipelineGeneration and its use of the pipeline stop newing; the Api and Cli sequence unchanged. U9f2 also removes RunPipelineGeneration's second sources-style port and its duplicate IContractReaderGateway. test: harness + generation features + Api tests<br/>done: ProposeScenarioExamples takes IScenarioExampleSources (IExampleGenerationSources plus IScenarioLinkSources), its generation is the internal static ScenarioExampleGenerations and GenerateExamplesFromScenariosUseCase is deleted (§10). IExampleGenerationReads extends IContractReaderGateway, so RunPipelineGeneration (7 to 6 parameters) drops its contract reader. Deviation: its two read ports are kept, IExampleGenerationReads (a reads port, not a sources port) and IDeliverySources, because one port extending both would be a Application feature port reaching Design and Proposal outside Published (a new gap, not allowed); its use cases are not changed.<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: ProposeContractExamplesUseCase.cs:10, ProposeScenarioExamplesUseCase.cs:11, ProposeImportedApiExamplesUseCase take Generate*UseCase"]"]
  U9 --> U9f2
  U9f2 -.requires.-> U9f1
  U9g["[x] {U9g} Case E: project src/Foundry.SharedKernel.Events, no dependency: IDomainEvent, IDomainEventHandler of T, IDomainEventPublisher; in Foundry.slnx; Infrastructure InProcessDomainEventPublisher, explicit DI registration, no reflection (AOT), a failing handler is logged and the command is not undone; architecture rules accept the project. test: harness + scripts/aot-check.sh<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectItemUseCase.cs:28 takes RememberCorrectionUseCase, decision 6 needs a domain event dispatcher"]
  U9 --> U9g
  U9h["[x] {U9h} Case E: the Proposal aggregate correction raises ItemCorrected; CorrectItemUseCase publishes ProposalItemCorrected (Foundry.Application.Proposal.Published) after commit; the handler RememberProposalCorrection in Application/TeamSpace replaces RememberCorrectionUseCase; a failure is logged as CorrectItemUseCase.cs:45 does today. test: harness + correction features<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: CorrectItemUseCase.cs:28 takes RememberCorrectionUseCase"]
  U9 --> U9h
  U9ha["[x] {U9h-a} Case E, rule 2b: CorrectItemUseCase keeps at most five constructor parameters once IDomainEventPublisher arrives: one sync read-only sources port ICorrectionSources (the clock and the ExampleEditing) served by an internal forwarding adapter; the second constructor, the memory and the log ports leave. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/Rules.cs:492: CorrectItemUseCase.cs:24 would take six parameters with IDomainEventPublisher (ProposalServices.cs:161 wires five)"]
  U9hb["[x] {U9h-b} Case E: a Published type may implement a domain event (Foundry.SharedKernel.Events): Rules IsPublishable admits the events namespace; counter-example for a Published type reading another feature. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/Rules.cs:126: a Published event implementing IDomainEvent reaches Foundry.SharedKernel.Events, which IsPublishable refuses"]
  U9hc["[x] {U9h-c} Case E: CorrectItemUseCase.Handle becomes HandleAsync(command, CancellationToken) so that the publish awaits; the Api endpoint and the test callers await it with their token. test: harness<br/>discovered: 560b3c5<br/>error: src/Foundry.Application/Proposal/CorrectItem/CorrectItemUseCase.cs:43: Handle is sync; PublishAsync needs a Task"]
  U9h --> U9ha
  U9h --> U9hb
  U9h --> U9hc
  S1["[ ] {S1} git mv Application/Shared/TeamContext to Application/TeamSpace; published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/TeamContext, needs U1 U2 U5 U9"]
  S --> S1
  S2["[x] {S2} git mv Application/Shared/Traffic to Application/Traffic; published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Traffic, needs U3"]
  S --> S2
  S3["[ ] {S3} git mv Application/Shared/Design to Application/Design; published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Design, needs U4 U8 U7"]
  S --> S3
  S4["[ ] {S4} git mv Application/Shared/ContractAudits to Application/ContractAudits; published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/ContractAudits, needs U7"]
  S --> S4
  S5["[ ] {S5} git mv Application/Shared/Contract to Application/ContractAudits (one context); published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Contract, needs U7"]
  S --> S5
  S6["[ ] {S6} git mv Application/Shared/Proposal to Application/Proposal; published queries, records and events go to its Published namespace, the others to the feature that uses them. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Shared holds use cases of Shared/Proposal/SubmitProposal, needs U6"]
  S --> S6
  S7["[ ] {S7} ComposeScenarioWorkflows, ComposeTrafficWorkflows, ReportTransitionCoverage, ScenarioFeatureReader, WorkflowViewBuilder git mv to Application/Design; SharedUsingAFeature empty. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:69: Application_shared_uses_no_feature lists ComposeScenarioWorkflows, ComposeTrafficWorkflows, ReportTransitionCoverage, ScenarioFeatureReader, WorkflowViewBuilder"]
  S --> S7
  F1["[ ] {F1} Replan: RunPipelineGenerationUseCase dissolves into Foundry.Cli GenerationPipeline, which sequences the queries and commands of Design, Proposal and Contract governance; the tolerance of ArchitectureTests.cs:59-61 goes. test: harness + foundry generate CLI tests<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:59: RunPipelineGenerationUseCase, PipelineGenerationViewModel use Design and Proposal"]
  F --> F1
  P1["[ ] {P1} Last wave: rerun Application_use_cases_take_at_most_five_parameters after U and S; split each remaining use case (expected: Proposal Open*PullRequest, Preview Contract*, AcceptAutomatically, CancelAutomaticAcceptance, RunPipelineGeneration) by a component or a consumer port. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:82: 18 use cases over the bound of 5 parameters"]
  P --> P1
  P2["[ ] {P2} Last wave: architecture test Constructors take at most 6 parameters for every class of Application, Domain and Infrastructure, with its counter-example; measured gaps listed as known gaps to empty or fixed when few; rule added to the Use case rules section of AGENTS.md. test: harness<br/>discovered: owner rule 2026-12-13<br/>error: no architecture test bounds constructors outside use cases"]
  P --> P2
  A1["[x] {A1} OBSOLETE 2026-12-13: the owner chose a Published namespace per context plus domain events; replaced by T2 and C1 to C5<br/>discovered: owner rule 2026-12-13<br/>error: blocked on the owner's decision"]
  A --> A1
  D1["[ ] {D1} Last wave: git mv DictionaryName and DictionaryNames from Domain.TeamSpace to Domain.TeamContext; remove the TeamContext, TeamSpace exception. test: harness<br/>discovered: 560b3c5<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:102: TeamContext uses TeamSpace.DictionaryName(s)"]
  D --> D1
  class U1a,U1b,U1c,U2a,U2b,U3a,U3b,U3c,U4a,U4b,U5a,U5b,U5c,U5d,U5e,U5f,U5g,U5h,U5i,U6a,U8c,U8d,U8e,U9a,U9b,U9c,U9d,U9e,U9f1,U9f2,U9g,U9h,S1,S2,S3,S4,S5,S6,S7,F1,P1,D1,P2 observed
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
  U8c -.requires.-> C4c
  U9h -.requires.-> U9g
  U1b -.requires.-> U1a
  F1 -.requires.-> S
  P1 -.requires.-> U
  P1 -.requires.-> S
  D1 -.requires.-> S1
  %% ----- replan 2026-12-13, owner rules refined (single assembly, Published namespaces, domain first) -----
  G --> T
  G --> R
  G --> E
  G --> K
  G --> M
  G --> X
  T["[ ] {T} The owner rules of 2026-12-13 are architecture tests, each with a shrinking known gap list and a counter-example<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/Rules.cs:87: UseCasesTakingAUseCase reads constructor parameters only; no rule on Published, adapters, domain services or commands"]
  T1["[x] {T1} Tests only: the use case rule reads IL references (NetArchTest dependencies, so a new XUseCase in a method counts), transitive through the concrete types of Application; counter-example with a new in a method body; known gaps 3: RetrieveAutomaticAcceptanceUseCase, RunPipelineGenerationUseCase, PreviewTrafficContractUseCase (type-level gap, through the static ContractCorrections.Digest; kept). test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/TeamContext/RetrieveAutomaticAcceptance/RetrieveAutomaticAcceptanceUseCase.cs:14: new RetrieveConfidenceThresholdUseCase(files), and RunPipelineGenerationUseCase.cs:49-61: seven new XUseCase, pass unseen"]
  T2["[x] {T2} Tests only: no Infrastructure type depends on a *UseCase but the *Services composition roots; known gaps the 24 adapters of the inventory and 4 Catalogue adapters of #651 (28); counter-example. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamGenerationSettings.cs:11: takes RetrieveGenerationSettingsUseCase, and 23 other adapters; no rule sees them"]
  T3["[x] {T3} Tests only: an Application feature uses another feature only through its Published namespace or Shared; it replaces the PipelineGeneration tolerance; known gaps measured; counter-example. test: harness<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:59-61: PipelineGeneration tolerated on Design and Proposal"]
  T4["[x] {T4} Published depends only on the Domain and itself, holds no *UseCase and no entity (no type of a Domain context but its value objects and the shared kernel); counter-example. test: harness<br/>discovered: ab04bc7<br/>error: no Published namespace exists yet: src/Foundry.Application/Shared/Design/ListTeamContracts/ListTeamContractsUseCase.cs is published beside its use case"]
  T5["[x] {T5} Tests only: a domain service (a file of a Services folder of Foundry.Domain, the namespaces are flat) references no I*Repository and no port; known gaps none measured; counter-example. test: harness<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs: no rule on Foundry.Domain.*.Services"]
  T6["[x] {T6} Tests only: a command handler takes a command that carries its identifier and returns void (any public *Command method, id Guid or *Id other than TeamSpaceId); known gaps the 33 measured; counter-example. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/OpenPullRequest/OpenPullRequestUseCase.cs:65: Handle(OpenPullRequestCommand) returns OpenedPullRequest, and 12 others"]
  T7["[x] {T7} Tests only: no class of Foundry.Application but a *UseCase, a *Handler of a domain event or a Published implementation holds a port (rule 2; domain ports by name: Repository, Recording, Writer, Checks); known gaps the 35 measured (2 from #651); counter-example. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/PathPatterns.cs:15 and 31 other Application classes hold ports without being use cases"]
  T --> T1
  T --> T2
  T --> T3
  T --> T4
  T --> T5
  T --> T6
  T --> T7
  C1 -.requires.-> T2
  C1 -.requires.-> T3
  C1 -.requires.-> T4
  K -.requires.-> T6
  A --> C1
  A --> C2a
  A --> C2a1
  A --> C2b
  A --> C2c
  A --> C2d
  A --> C3a
  A --> C3b
  A --> C3c
  A --> C3d
  A --> C4a
  A --> C4b
  A --> C4c
  A --> C4d
  A --> C5
  C1["[x] {C1} Foundry.Application.Traffic.Published: IObservedTraffic (Exchanges, Window); the query interface and its records live in the Published namespace; a public class of the upstream Application that is not a use case implements it with its ports and the domain (the body of RetrieveObservationWindowUseCase, no entry point); adapters ObservedTrafficExchanges and TrafficObservationWindows call it. test: harness; with it, T4 detects entities and value objects without the nonexistent .ValueObjects. namespace (T4 is vacuous until the first Published); Shared may use a Published namespace (src/AGENTS.md §8), so the Shared consumers of the traffic records reference Traffic.Published<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/ObservedTrafficExchanges.cs:11: takes ListObservedExchangesUseCase; TrafficObservationWindows.cs:11: takes RetrieveObservationWindowUseCase"]
  C2a["[x] {C2a} Foundry.Application.TeamSpace.Published: ITeamSpaceSettings (Generation, GenerationIfSeeded, Dictionaries, AiChoiceOf) with its records GenerationSettings, DictionaryValues and AiChoice moved there; TeamSpace.TeamSpaceSettings implements it; RetrieveTeamDictionaries and RetrieveAiChoice (no entry point) removed; RetrieveGenerationSettings kept (Cli); adapters TeamGenerationSettings, TeamDictionaryFiles, TeamAiChoices rewired; Skills moved to C2a1. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamGenerationSettings.cs:11, TeamDictionaryFiles.cs:11, TeamAiChoices.cs:11: take Team context use cases"]
  C2a1["[x] {C2a1} Skills reach TeamSpace.Published: TeamSkills and its value objects move to Foundry.Domain.SharedKernel (they are read by TeamSpace and Design), then ITeamSkills is published; TeamSkillFiles rewired. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamSkillFiles.cs:12: takes RetrieveTeamSkillsUseCase; Domain.TeamContext.TeamSkills is not a SharedKernel type (T4)"]
  C2b["[x] {C2b} TeamSpace.Published, choices: DisabledAlgorithms, GherkinMappings, TrafficMappings, DiscardedValues; adapters TeamDisabledAlgorithms, TeamGherkinMappings, TeamTrafficMappings and the read of TeamValueDiscards rewired. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamDisabledAlgorithms.cs:11, TeamGherkinMappings.cs:11, TeamTrafficMappings.cs:11, TeamValueDiscards.cs:12: take Team context use cases"]
  C2c["[x] {C2c} TeamSpace.Published, repositories and audits: DeclaredContractFiles, RepositoryOwner, PrimarySource, AuditRuleChoices; six adapters of Design, Proposal and ContractAudits rewired. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamDeclaredContractFiles.cs:11, Design/TeamRepositoryOwners.cs:11, Proposals/ProposalRepositoryOwners.cs:11, ContractAudits/TeamDeclaredRepositories.cs:11, TeamPrimarySources.cs:11, TeamAuditRuleChoices.cs:11: take Team context use cases"]
  C2d["[x] {C2d} TeamSpace.Published, workflow inputs: Links, Transitions; TeamWorkflowInputs calls TeamSpace.Published and Traffic.Published; the confidence threshold rule shared by RetrieveAutomaticAcceptance and RetrieveConfidenceThreshold goes to Domain.TeamContext. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamWorkflowInputs.cs:12: takes five use cases of Team context and Traffic"]
  C3a["[x] {C3a} Foundry.Application.Design.Published: TeamContracts and ServedHosts; adapters DesignTeamContracts (ContractAudits) and ContractServedHosts (Traffic) rewired. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/ContractAudits/DesignTeamContracts.cs:12: takes ListTeamContractsUseCase; Traffic/ContractServedHosts.cs:14: takes ListServedHostsUseCase"]
  C3b["[x] {C3b} Design.Published for Catalogue: ApiDivergenceCounts and ImportedContractText; TestDesignTrafficDivergences and the Design half of PublishedContractTexts rewired. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Catalogue/TestDesignTrafficDivergences.cs:12: takes CountApiDivergencesUseCase; PublishedContractTexts.cs:13: takes RetrieveImportedContractTextUseCase"]
  C3c["[x] {C3c} Redo of U7c and U7d: Design.Published TeamContract and ImportedContractText for Contract governance; ports ITeamContracts and IImportedContractTexts of the branch reused. Delete RetrieveImportedContractTextUseCase, its query, its registration in CatalogueServices and its test constructions; AuditImportedContractUseCase reads IDesignImportedContractTexts. test: harness<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/UseCaseKnownGaps.cs: TakingAUseCase lists CorrectContractUseCase, UpdateContractToTrafficUseCase, AuditImportedContractUseCase"]
  C3d["[x] {C3d} Redo of U8a: Design.Published ScenarioWorkflows and TrafficWorkflows; port IWorkflowComposition of the branch reused in Proposal. test: harness + workflow features<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/UseCaseKnownGaps.cs: TakingAUseCase lists Preview and Download Scenario and Traffic workflow use cases, which take Compose*WorkflowsUseCase"]
  C4a["[x] {C4a} Foundry.Application.ContractAudits.Published for Catalogue: OperationsDescription, ContractVersion, Compatibility, ImportedContractAudit; ProjectCatalogue and ProposedVersionPass take Catalogue ports; ListContractSources builds the compatibility from Domain.Contract CompatibilityClassifier. test: harness + Catalogue features<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Catalogue/PublishedContractTexts.cs:13: takes DescribeContractOperationsUseCase; UseCaseKnownGaps.cs: ProjectCatalogueUseCase, ListContractSourcesUseCase<br/>revised 2026-12-14: the four Published interfaces IContractOperations, IContractIdentities, IContractCompatibilities, IImportedContractAudits (ContractAudits.Published, sync) are implemented in ContractAudits by the three former use cases renamed (ContractOperationsDescriptions, ContractIdentities, ImportedContractAudits) and the new ContractCompatibilities; the Published DTOs move with them (ContractAudits.Published, no Shared type); ClassifyCompatibilityUseCase stays a use case for Proposal and Design (C4b, C5), sharing ContractCompatibilityViews; ListContractSourcesUseCase takes IContractCompatibilities; the Catalogue adapters are rewired and four adapters leave UseCaseKnownGaps"]
  C4b["[x] {C4b} Redo of U7a (Proposal) and U7b: ContractAudits.Published Correction, TrafficUpdate, Compatibility; ports of the branch reused. test: harness + Proposal contract features<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/UseCaseKnownGaps.cs: TakingAUseCase lists the Open and Preview ContractCorrection and ContractUpdate use cases<br/>revised 2026-12-14: no branch port reused. Proposal reads Contract governance through its own synchronous ports IContractCorrectionAnswers, IContractTrafficUpdates and IProposedCompatibility, with Proposal-owned records (ContractCorrectionDraft, CorrectionFinding, ProposedCompatibility, ProposedCompatibilityChange), each served by an Infrastructure ACL adapter (GovernedCorrections, GovernedUpdates, GovernedCompatibility in Infrastructure/Proposals) that calls the Published interface of ContractAudits.Published and translates field by field, deciding nothing. ContractCorrectionAnswers and ContractUpdateAnswers implement the Published interfaces in ContractAudits; ContractCompatibilityViews moves to ContractAudits; ClassifyCompatibilityUseCase deleted; the four Proposal use cases leave TakingAUseCase; no constructor grows"]
  C4c["[x] {C4c} Redo of U8b: ContractAudits.Published IContractLinks (query Propose, records ContractLinksProposal, ProposedLinkView, ProposeContractLinksQuery); ContractLinkAnswers implements it (the use case is no entry point's, so no internal static); Proposal's PreviewScenarioWorkflowsUseCase takes its own port IContractLinkProposals with records ProposedContractLinks and ProposedContractLink, served by the ACL GovernedContractLinks (Infrastructure/Proposals, calls IContractLinks, translates field by field). test: harness<br/>revised 2026-12-14: the downstream is Proposal (Foundry.Application.Proposal.PreviewScenarioWorkflows), not Design; the port name is reused from the branch, its code is not; both registrations sit in ContractAuditServices as the other governed adapters; no constructor grows (Preview 3 parameters, ContractLinkAnswers 1, GovernedContractLinks 1); PreviewScenarioWorkflowsUseCase leaves TakingAUseCase<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/UseCaseKnownGaps.cs: TakingAUseCase lists PreviewScenarioWorkflowsUseCase, which takes ProposeContractLinksUseCase"]
  C4d["[x] {C4d} Catalogue owns its records: CatalogueOperationDescription, ProposedVersionIdentity, CatalogueAuditSummary, CatalogueCompatibility; the four Catalogue adapters map from ContractAudits.Published; the stores keep their persisted JSON shape. test: harness + Catalogue features + storage features<br/>discovered: bde116db1<br/>error: src/Foundry.Application/Catalogue/ProjectCatalogue/IContractCompatibility.cs:1: the Catalogue port still carries Contract governance Published records (ContractCompatibilityViewModel)"]
  C5["[x] {C5} Foundry.Application.Proposal.Published: IProposedApis (Proposed) and IMergedExamples (Merged) for Catalogue, with their records ProposedApiViewModel and MergedExampleViewModel; ProposedApiList and MergedExampleList (public, no entry point) implement them; ListProposedApis and ListMergedExamples (no caller in Api or Cli) removed; ProposedApisOfTeamSpaces and ProposalMergedExamples rewired. The event ProposalItemCorrected is NOT part of C5: it moves to U9h, which needs the event infrastructure of U9g. test: harness<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Catalogue/ProposedApisOfTeamSpaces.cs:10: takes ListProposedApisUseCase; ProposalMergedExamples.cs:11: takes ListMergedExamplesUseCase"]
  C2a -.requires.-> C1
  C2a1 -.requires.-> C2a
  C2b -.requires.-> C2a
  C2c -.requires.-> C2a
  C2d -.requires.-> C2b
  C3a -.requires.-> C1
  C3a -.requires.-> R3b
  C3b -.requires.-> C3a
  C3c -.requires.-> C3a
  C3d -.requires.-> C3a
  C4a -.requires.-> C3b
  C4a -.requires.-> R2b
  C4b -.requires.-> C4a
  C4b -.requires.-> C3c
  C4c -.requires.-> C4a
  C4d -.requires.-> C4a
  C5 -.requires.-> C1
  U7 -.requires.-> C3c
  U7 -.requires.-> C4a
  U7 -.requires.-> C4b
  U8 -.requires.-> C3d
  U8 -.requires.-> C4c
  U9h -.requires.-> C5
  R["[ ] {R} Rule 2 (src/AGENTS.md section 2): no Application class but a use case holds a port; shared logic in the Domain (entity or value object first), plumbing duplicated in each use case<br/>discovered: ab04bc7<br/>error: about 32 public classes of Foundry.Application hold ports without being use cases, among them src/Foundry.Application/Shared/Design/ApiOwnership.cs:10 and Design/PathPatterns.cs:15"]
  R1a["[x] {R1a} RepositoryDeclaration and RepositoryAccess: their rule goes to Domain.TeamContext (value object), each caller reads ITeamBindings and ITeamRepositoriesGateway itself. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/TeamContext/RepositoryDeclaration.cs:6, RepositoryAccess.cs:11<br/>Done as AllowedRepositories.Reaches plus one sync port ITeamRepositoryReads (PreviewContractUpdateUseCase was at 6 parameters); TeamContracts keys the bindings read by team space."]
  R1b["[x] {R1b} ReviseTeamFolder: the revision rule goes to Domain.TeamContext; TeamFolderChanges callers read the folder through their ports. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/TeamContext/ReviseTeamFolder.cs"]
  R2a["[x] {R2a} TeamRulesets: the ruleset choice goes to Domain.Contract (value object from AuditRuleChoices); its callers read IAuditRuleChoices themselves. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/ContractAudits/TeamRulesets.cs:14"]
  R2b["[x] {R2b} OwnedAudits: the ownership filter goes to Domain.Contract; each audit use case reads its ports itself. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/ContractAudits/OwnedAudits.cs:12<br/>revised during the leaf: one synchronous read-only port IOwnedAuditSources (forwarding adapter OwnedAuditSourceReader) for the four audit use cases (the constructors would pass 5 otherwise); the filter is the Domain value AuditVisibility; the internal static OwnedAuditLists holds the reads and the refusals as not found"]
  R3a0["[x] {R3a0} OBSOLETE 2026-12-13: moving ImportedApi and OwnedApi to Domain breaks FA001 (6 fields, at most 2); the ownership rule is already in the domain (ApiOwner.OfImporter), so the remaining mapping is a pure factory OwnedApi.Of(ImportedApi, owners) on the Application record, behind the synchronous port IOwnedApis (adapter OwnedApis, internal; revised during the leaf, see R3a)<br/>discovered: R3a worker<br/>error: src/Foundry.Application/Shared/Design/ApiOwnership.cs:24-35: the mapping ImportedApi to OwnedApi uses Application types a Domain value object cannot reference"]
  R3a["[x] {R3a} ApiOwnership and ApiChangeRights: ApiOwner already holds the rule (U1a); each Propose* and ProjectCatalogue reads IMicrocksContractsGateway and IRepositoryOwners and asks ApiOwner. test: harness; the class leaves the known gaps of T7; shape decided 2026-12-13: ApiOwnership and ApiChangeRights dissolve; the mapping becomes the pure static factory OwnedApi.Of(ImportedApi, IReadOnlyList of owners or the owner lookup result) with no port, each caller reads IMicrocksContractsGateway and IRepositoryOwners itself (thin plumbing accepted); revised during the leaf: a synchronous port IOwnedApis (adapter OwnedApis, internal) over the pure statics of OwnedApi, so that the 12 callers keep their arity instead of taking three ports each<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/Design/ApiOwnership.cs:10, ApiChangeRights.cs:13"]
  R3b["[x] {R3b} TeamContractSources (U4b) and TeamRestContracts: the port ITeamContractSources (synchronous) has the adapter TeamContractSourcesReader (internal, Infrastructure) that only reads and delegates to the pure statics of TeamContracts (Of, with the reads passed as the record TeamContractReads of delegates: the tolerance of unreached sources and the declared-repository gate MayRead); TeamRestContracts becomes a pure static taking the read function; ListTeamContracts, ListServedHosts, TrafficFlows, PathPatterns read the port. test: harness; both classes leave the known gaps of T7 revised during the leaf: pure statics on TeamContracts and TeamRestContracts, no domain value object (no domain rule; the tolerance uses Application exceptions); TeamRestContracts takes the read function, not the gateway, because the architecture rule counts a port passed as a parameter; the git-first ordering stays in TeamRestContracts so that ListTeamContracts keeps its order<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/Design/ListTeamContracts/TeamContractSources.cs:13, src/Foundry.Application/Design/TeamRestContracts.cs"]
  R3c["[x] {R3c} PullRequestContracts, ScenarioFeatureReader, WorkflowViewBuilder, ScenarioLinks: inlined in their use cases, any rule to Domain.Design. test: harness; the class leaves the known gaps of T7<br/>revised during the leaf: PullRequestContracts dissolves (the Catalogue adapter reads IRepositoryPullRequestsGateway); ScenarioFeatureReader becomes the domain static ScenarioFeatureReads (bounds, tolerant read, the reader passed as a delegate), ScenarioWorkflowsOfDesign takes IScenarioReaderGateway and IGeneratedDocumentWriterGateway (5 parameters); WorkflowViewBuilder: the document view is private to ScenarioWorkflowsOfDesign, the deduced view is WorkflowViews.Deduced; ScenarioLinks becomes the port IScenarioLinkSources (adapter ScenarioLinkSourcesReader), the domain ScenarioMappings.Of keeps the references naming a scenario<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Shared/Design/PullRequestContracts/PullRequestContracts.cs:11, ComposeScenarioWorkflows/ScenarioFeatureReader.cs:10, WorkflowViewBuilder.cs:11, Design/ScenarioLinks.cs:13"]
  R4a["[x] {R4a} Redo of the U9a component: PathPatterns becomes the Domain.Design value object PathPatternCatalog (contract paths, observed paths, dictionaries, PathDecisions); ListPathPatterns, ConfirmPathPattern, CorrectPathPattern, ConsolidateTrafficContract and PathDecisionRecorder read the one port IPathPatternSources and the journal and build it; unit test of PathPatternCatalog. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/PathPatterns.cs:15: component shared by five classes"]
  R4b["[x] {R4b} Redo of the U9d component: ContractCoverage becomes a Domain.Design value object built by MeasureContractCoverage and RetrieveContractDepartures from their ports (over five ports: Api sequences MeasureContractCoverage then RetrieveContractDepartures, which takes the coverage in its query); unit test. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/MeasureContractCoverage/ContractCoverage.cs:21: component shared by two use cases<br/>revised during the leaf: ContractCoverage became an internal static Measure(query, sources, patterns) over one sync port IContractCoverageSources (adapter ContractCoverageSourceReader); no domain value object, because the rules sit on Application types; no Api sequencing; harness tests plus a counting test"]
  R4c["[x] {R4c} TrafficFlows, TrafficCandidates, TrafficCalls: flow and candidate rules to Domain.Design value objects, reads inlined in their use cases. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/TrafficFlows.cs, TrafficCandidates.cs, TrafficCalls.cs<br/>revised during the leaf: TrafficFlows, TrafficCalls and TrafficCandidates became internal statics of Foundry.Application.Design (no domain value object: their rules read Application types, MappedFlows and TeamRestContracts.Read, as R3b and R4b); every read comes through the existing sync port IFieldDivergenceSources (no new port, no adapter, no guard list change), its adapter FieldDivergenceSourceReader unchanged; the use cases take that port (ReadTrafficCounts 2 parameters, BindTrafficFlows 1, ConsolidateTrafficContract 4, CountObservedTraffic 4, ProposeTrafficExamples 5, ListTrafficCandidates 1); the DI registrations of the two classes are removed; unit fixtures build FieldDivergenceSourceReader; review of the traffic flows: ReadTrafficCounts and BindTrafficFlows keep their own ports (ReadTrafficCounts 3 parameters: ISummedTrafficCountsGateway, ITeamContractSources, IContractReaderGateway; BindTrafficFlows 5, at most 5); ConsolidateTrafficContract drops its journal port (its decisions come through the sources port); the port is renamed ITrafficDesignSources and its adapter TrafficDesignSourceReader"]
  R5a["[x] {R5a} ItemDecisions and ProposedContractDecisions: the decision steps go to the Proposal aggregate; each Accept, Reject, Correct use case loads, decides, saves. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/ItemDecisions.cs, ProposedContractDecisions.cs<br/>Done: the decisions were already in Domain (Proposal.Decide and Correct, ProposedContract.Accept and Reject); the two classes held only find, clock, journal and commit, now inline in the five use cases. No rule moved, so no new domain test; no new port."]
  R5b["[x] {R5b} DeliveryGate and PullRequestDescriptions: DeliveryGate becomes a Domain.Proposal service (src/AGENTS.md section 9), descriptions a Domain.Proposal value object. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/DeliveryGate.cs:12, PullRequestDescriptions.cs<br/>revised during the leaf (rework of the first attempt): DeliveryGate is an internal static class of Foundry.Application.Proposal, stateless: the rejection filter, the checks and the team space's writer are arguments of its five methods, so no port is held and no Services rule applies. PullRequestDescriptions becomes the public static PullRequestTexts (Describe and Generated take the team space's language as a Func, read after DescribeTo, and the markdown); PullRequestMarkdown becomes public, still in its known gap. One sync read-only port IDeliverySources (Filter, Checks, Writer(team), Describe(proposal, team)) replaces the gate parameter one for one in the use cases (exception 4c: its callers are sync); OpenPullRequest is back at 9 constructor parameters and AcceptAutomatically at 6, their original counts. Adapter DeliverySources (Infrastructure, public because the CLI composition root builds it; it wires only) and GeneratedPullRequestText (internal, reads the language lazily at Write)"]
  R5c["[x] {R5c} ContractCorrections, TeamFolderChanges, CorrectionPullRequests, ContractChangeTrace, PullRequestTrace, MergeEligibility: rules to Domain.Proposal, reads inlined. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/ContractCorrections.cs:14, TeamFolderChanges.cs:15, MergeAutomatically/MergeEligibility.cs:15<br/>revised during the leaf: the trace is no longer a use case field but a facade. IPullRequestJournals (Now, Record, Decisions, StatusesOf, Deliver) and IContractChangeJournal (Now, Record) are pure sync I/O facades; their adapters PullRequestJournals and ContractChangeJournal in Infrastructure/Proposals only forward to the gateways and the clock. The best-effort decision is the internal statics PullRequestTraces and ContractChangeTraces in Application, called by the use cases (PullRequestTraces with their IPullRequestLog; ContractChangeTraces through IContractChangeJournal.NotKept, the log being the adapter's), so Infrastructure calls no Application logic. Production DI builds OpenPullRequestUseCase with StandardErrorPullRequestLog; journal failures are logged as before, and an automatic merge failure, silent until now, is now logged too, to stderr: accepted by the coordinator. TrafficDesignServices resolves IContractChangeJournal from the container. The log of an entry the contract journal could not keep is folded into the facade as NotKept, so the contract use cases keep 8 parameters. Interleaving change: Proposal.JournalPullRequest only decides (no callback, a capturing lambda cannot be a method group); the decisions are read under the proposal lock and recorded just after it, so a decision taken in between may be journaled after the pull request's. Constructors: OpenPullRequest 3 to 1 (test-only overloads removed; TraceDoubles in the tests holds the null journals, the silent logs and the OpenPullRequest builder); OpenContractCorrection 1 to 1 and OpenContractUpdate 1 to 1 (the trace parameter becomes IContractChangeJournal, 8 parameters unchanged); MergeAutomatically 3 unchanged. IMergeSources is a read-only port adapted by MergeSourcesReader; MergeEligibility is the static. The digest test is the three-way check of a217 again (main, release, none); its preview-based duplicate is removed. The four open-pull-request commands return the same values."]
  R6["[x] {R6} ProposedVersionComparer: the comparison goes to Domain.Catalogue beside VersionPrecedence; ProjectCatalogue reads its ports. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Catalogue/ProjectCatalogue/ProposedVersionComparer.cs<br/>revised during the leaf: the operationId naming and grouping went to Domain ChangedOperations; the pass (first by path order, read once, pull request outcome, KeptOrComparedAgain) stays in Application as the static ProposedVersionPass because it catches Design exceptions (RepositoryUnavailable, ImportedApiNotFound, ContractNotSupported) until X1; one sync port IProposedVersionSources"]
  R7a["[x] {R7a} U9c part 1: value object Domain.Design FieldDivergences built from the contract and the observed exchanges; ListFieldDivergencesUseCase builds it; unit test. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/ListFieldDivergences/ListFieldDivergencesUseCase.cs: taken by four use cases"]
  R7b["[x] {R7b} U9c part 2: DecideDivergence and ProposeMicrocksTest read the exchanges and the contract and build FieldDivergences instead of taking ListFieldDivergencesUseCase. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/UseCaseKnownGaps.cs: TakingAUseCase lists DecideDivergenceUseCase, ProposeMicrocksTestUseCase<br/>revised during the leaf: one read-only port IFieldDivergenceSources (forwarding adapter) and the internal static FieldDivergenceLists.Listed(sources, id) called by each use case"]
  R7c["[x] {R7c} U9c part 3: internal FollowedDivergences becomes the Domain.Design value object DivergenceFollowUps (decisions and settings); ListDivergenceFollowUps and RetrieveContractDepartures build it; unit test. test: harness; the class leaves the known gaps of T7<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/FollowedDivergences.cs:12: internal class holding two ports<br/>after R7b: FollowedDivergences holds the sources port plus settings and journal; ListDivergenceFollowUps and RetrieveContractDepartures already read the sources port"]
  R --> R1a
  R --> R1b
  R --> R2a
  R --> R2b
  R --> R3a
  R --> R3b
  R --> R3c
  R --> R4a
  R --> R4b
  R --> R4c
  R --> R5a
  R --> R5b
  R --> R5c
  R --> R6
  R --> R7a
  R --> R7b
  R --> R7c
  R1a -.requires.-> T7
  R2a -.requires.-> T7
  R3a -.requires.-> T7
  R --> R3a0
  R4a -.requires.-> T7
  R5a -.requires.-> T7
  R6 -.requires.-> T7
  R7a -.requires.-> T7
  R1b -.requires.-> R1a
  R2b -.requires.-> R2a
  R3b -.requires.-> R3a
  R3c -.requires.-> R3b
  R4b -.requires.-> R4a
  R4c -.requires.-> R4b
  R5b -.requires.-> R5a
  R5c -.requires.-> R5b
  R7b -.requires.-> R7a
  R7c -.requires.-> R7b
  R4b -.requires.-> R7c
  U9c -.requires.-> R7a
  U9c -.requires.-> R7b
  U9c -.requires.-> R7c
  U9e -.requires.-> R3b
  U9f1 -.requires.-> R3a
  P1 -.requires.-> R
  E["[ ] {E} A command changes only its context; another context reacts by a domain event, or the entry point sequences the two<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/ProposalSubmissions.cs:10 and TeamValueDiscards.cs:12: a Design command writes into Proposal and Team context"]
  E2["[ ] {E2} Owner question 4: the Design generations become queries answering a draft; the Api and Foundry.Cli send SubmitProposalCommand with the ProposalId they create; IProposalSubmissions and ProposalSubmissions deleted. test: harness + generation features + Api tests<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/ProposalSubmissions.cs:10: takes SubmitProposalUseCase"]
  E2a["[ ] {E2a} Owner question 4, part 1 (owner chose option a): the Design generations without AI become queries answering a draft (ProposedExamples); GenerationEndpoints, TrafficEndpoints, ArazzoExamplesEndpoints and the Cli GenerationPipeline send SubmitProposalCommand with the ProposalId they create. test: harness + generation features + Api and Cli tests<br/>discovered: 19f6439<br/>error: the generation use cases submit through IProposalSubmissions while they answer"]
  E2b["[ ] {E2b} Owner question 4, part 2 (owner chose option a): AI gap filling becomes its own command FillExampleGapsCommand returning nothing (it writes the AI journal and outputs); the four entry points send it first, then the draft query reads the stored AI answers, then SubmitProposalCommand. test: harness + AI generation features + Api and Cli tests<br/>discovered: 19f6439<br/>error: AI gap filling writes the journal and outputs inside the generation, so the generation cannot be a query"]
  E3["[x] {E3} Owner question 4: DiscardObservedValue becomes a Design query; the endpoint sends Team context DiscardTeamValueCommand. test: harness + dictionary proposal features<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Design/TeamValueDiscards.cs:12: takes DiscardTeamValueUseCase"]
  E --> E2
  E --> E3
  E -.requires.-> U9h
  E3 -.requires.-> U9e
  E3 -.requires.-> C2b
  E2 -.requires.-> U9f2
  E --> E2a
  E --> E2b
  E2a -.requires.-> YDe4b
  E2b -.requires.-> E2a
  E2 -.requires.-> E2a
  E2 -.requires.-> E2b
  F1 -.requires.-> E2
  K["[ ] {K} A command receives its identifier and returns nothing; the entry point reads the result by a query<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/OpenPullRequest/OpenPullRequestUseCase.cs:65: returns OpenedPullRequest"]
  K1["[x] {K1} Design: ConfirmPathPattern, CorrectPathPattern, DecideDivergence, GenerateArazzoExamples return nothing. test: harness + Api tests<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Design/ConfirmPathPattern/ConfirmPathPatternUseCase.cs:19: returns PathPatternListViewModel"]
  K2["[ ] {K2} Proposal: OpenPullRequest, OpenContractCorrectionPullRequest, OpenContractUpdatePullRequest, OpenTeamFolderPullRequest record the forge reference on the aggregate and return nothing; waiting for an owner decision on persisting the forge reference. test: harness + Api tests<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/OpenPullRequest/OpenPullRequestUseCase.cs:65: returns OpenedPullRequest"]
  K2a["[x] {K2a} Proposal: AcceptProposedContract, RejectProposedContract and CancelAutomaticAcceptance return nothing; the entry point reads the result back with RetrieveProposedContract, or RetrieveWithdrawal for the withdrawal. test: harness + Api tests<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Proposal/AcceptProposedContract/AcceptProposedContractUseCase.cs:14: returns ProposedContractViewModel"]
  K3["[x] {K3} Team context: SetUpTeamSpace returns nothing. test: harness + Api tests; SetUpTeamSpaceCommand keeps TeamSpaceId as its only identifier, so the use case stays in the CQS gaps until K decides whether the team space counts as the setup's identifier<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/FirstLaunch/SetUpTeamSpace/SetUpTeamSpaceUseCase.cs:15: returns SetupOverviewViewModel"]
  K --> K1
  K --> K2
  K --> K2a
  K --> K3
  K -.requires.-> T6
  K1 -.requires.-> R4a
  K2 -.requires.-> R5a
  M["[ ] {M} Each context wired by one AddContextModule; adapters and concrete repositories internal; I*Repository only for aggregates<br/>discovered: ab04bc7<br/>error: 141 public classes in src/Foundry.Infrastructure; 15 *Services classes"]
  M1["[ ] {M1} Per context: AddDesignModule, AddProposalModule, AddTeamSpaceModule, AddContractAuditsModule, AddTrafficModule, AddCatalogueModule replace the *Services classes; their adapters and concrete repositories become internal (InternalsVisibleTo the two test projects). test: harness + Api and Cli tests<br/>discovered: ab04bc7<br/>error: src/Foundry.Infrastructure/Proposals/ProposalServices.cs: wires use cases of Design and Team context"]
  M2["[x] {M2} OBSOLETE 2026-12-13: IReplicaTrafficCountsRepository saves and removes the aggregate root ReplicaTrafficCounts, so src/AGENTS.md section 4 keeps it a Repository in Domain; no rename<br/>discovered: ab04bc7<br/>error: src/Foundry.Domain/Design/IReplicaTrafficCountsRepository.cs: a read counter named Repository"]
  M --> M1
  M --> M2
  M1 -.requires.-> S
  X["[ ] {X} No context uses a gateway, exception or record of another context outside its Published<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Catalogue/ProjectCatalogue/ProposedVersionComparer.cs:143: catches Design ImportedApiNotFoundException"]
  X1["[ ] {X1} Catalogue and Contract governance catch their own refusal instead of Design ImportedApiNotFoundException and ContractNotSupportedException. test: harness; shape decided 2026-12-13: a Catalogue port whose adapter calls Design.Published (C3b) and translates its refusal into the Catalogue one, never a use case; after C3b and C4a<br/>discovered: ab04bc7<br/>error: src/Foundry.Application/Catalogue/ProjectCatalogue/ProposedVersionComparer.cs:143 and Shared/ContractAudits/OwnedAudits.cs:68"]
  X2["[ ] {X2} Last: the known gaps left in T3 become Published records or downstream types. test: harness<br/>discovered: ab04bc7<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:59: about 130 files of Application use Application.Shared of another context"]
  X --> X1
  X1 -.requires.-> C3b
  X1 -.requires.-> C4a
  X --> X2
  X -.requires.-> A
  X2 -.requires.-> S
  X2 -.requires.-> T3
  S1 -.requires.-> C2c
  S1 -.requires.-> C2d
  S2 -.requires.-> C1
  S3 -.requires.-> C3b
  S3 -.requires.-> C3d
  S4 -.requires.-> C4a
  S5 -.requires.-> C4b
  S6 -.requires.-> C5
  S6 -.requires.-> E2
  class T,T1,T2,T3,T4,T5,T6,T7,C1,C2a,C2a1,C2b,C2c,C2d,C3a,C3b,C3c,C3d,C4a,C4b,C4c,C4d,C5,R,R1a,R1b,R2a,R2b,R3a,R3b,R3c,R4a,R4b,R4c,R5a,R5b,R5c,R6,R7a,R7b,R7c,E,E2,E2a,E2b,E3,K,K1,K2,K2a,K3,M,M1,X,X1,X2 observed
  class A1,M2,R3a0,U7a,U7b,U7c,U7d,U7e,U8a,U8b obsolete
  Y["[ ] {Y} Async: I/O is async end to end with the CancellationToken of the entry point; the Domain stays synchronous and pure; not a prerequisite of the other waves; a port created by another leaf is born async with a CancellationToken last<br/>discovered: 28e0438<br/>error: src/Foundry.Application and src/Foundry.Domain: 135 port interfaces, none returns a Task; 110 adapters, 152 use cases, 99 Api endpoints synchronous; no Ctrl+C token in src/Foundry.Cli/Program.cs:9"]
  YT1["[x] {YT1} Tests only: no blocking wait in src, read in the IL through Mono.Cecil (calls to Task.Wait, Task of T get_Result, TaskAwaiter GetResult), so a property named Result is not a false positive; known gaps the four files below; counter-example fixture that calls GetAwaiter().GetResult(). test: harness<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Proposal/FileProposalStore.cs:351, TeamContext/DeclarationFiles.cs:41-42, Ai/CopilotCliEngine.cs:123, Ai/OpenAiCompatibleEngine.cs:121 and 257: GetAwaiter().GetResult()"]
  YT2["[x] {YT2} Tests only: every method of an interface of Application and Domain that returns Task, ValueTask (generic or not) or IAsyncEnumerable takes a CancellationToken as its last parameter; no gap today; counter-example fixture interface with ReadAsync(string). test: harness<br/>discovered: 28e0438<br/>error: no rule: a new async port could be born without a CancellationToken"]
  YT3["[x] {YT3} Tests only: Domain types other than the I*Repository interfaces depend on no System.Threading.Tasks type and no CancellationToken (Rules.DependsOnNone); no gap today; owner decision 2026-12-13: the I*Repository interfaces are the only exception (entities, value objects and domain services stay synchronous); two counter-examples: a domain value object returning a Task fails, an I*Repository returning a Task passes. test: harness<br/>discovered: 28e0438<br/>error: no rule: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:29 lets the Domain use System.Threading.Tasks"]
  YT4["[x] {YT4} Tests only: no CancellationToken.None and no default CancellationToken in src (source scan); known gaps the two measured; counter-example fixture text. test: harness<br/>discovered: 28e0438<br/>error: src: two CancellationToken.None or default tokens today, and nothing stops a leaf from adding more"]
  YC1["[x] {YC1} Cli: Program.Main becomes async Task of int; one CancellationTokenSource cancelled by Console.CancelKeyPress (the event is cancelled so the process ends cleanly); ICommandRun.Run takes the token and every command receives it. test: harness + Cli tests, one of them cancels the token and expects the interrupted exit code<br/>discovered: 28e0438<br/>error: src/Foundry.Cli/Program.cs:9: public static int Main(string[] args), no CancellationToken in Foundry.Cli"]
  YS1["[x] {YS1} Stores, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: StoreFiles and JsonLinesJournal get ReadAsync, WriteAsync, AppendAsync over FileStream with useAsync and await Task.Delay(retry, token) for the lock instead of Thread.Sleep. test: harness + store tests<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Stores/StoreFiles.cs: Thread.Sleep and sync File calls (23 files of Infrastructure use sync File IO)"]
  YS2["[x] {YS2} SQLite, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: SqliteStateDatabase gets OpenAsync, WriteAsync and VersionAsync over the ADO.NET async API with the token (Dapper.AOT refuses a CommandDefinition, DAP057, and intercepts no token-carrying overload). test: harness + storage integration tests<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Stores/SqliteStateDatabase.cs: Dapper Query and Execute are sync (3 of 4 Dapper files)"]
  YS3["[x] {YS3} HTTP, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: ForgeHttp, MicrocksReads, GitHubApi, AzureDevOpsApi, FoundryInstance get SendAsync paths with the token. test: harness + Microcks and forge integration tests<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Forges/ForgeHttp.cs, Microcks/MicrocksReads.cs, GitHub/GitHubApi.cs, AzureDevOps/AzureDevOpsApi.cs, FoundryInstances/FoundryInstance.cs: HttpClient.Send, synchronous"]
  YTr1["[x] {YTr1} Traffic ports and adapters, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: ITraceReaderGateway, IRecordingReaderGateway, ITrafficTokensGateway, IExchangeLog, ITeamTrafficSettingsGateway. test: harness + adapter tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Traffic and Shared/Traffic: five ports, all synchronous"]
  YTr2["[x] {YTr2} Traffic use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): IngestTraces, ImportHarFile, KeepQueuedTraces, ForgetExpiredTraffic, SummarizeTrafficReception, ListObservedExchanges, RetrieveObservationWindow; Foundry.Api Traffic endpoints, TrafficCommand. test: harness + Gherkin features + Api tests. Revised during the leaf: ListObservedExchanges stays sync (its port is the sync Published IObservedTraffic), RetrieveObservationWindow does not exist (IObservedTraffic.Window), Cli TrafficCommand calls no use case (HTTP ImportHar) and waits for the Cli RunAsync leaf<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Traffic: seven synchronous use cases"]
  YTr3["[ ] {YTr3} Traffic, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YTr2: the sync members of Traffic ports have no caller"]
  YTr2b["[ ] {YTr2b} Traffic Published, async: IObservedTraffic gains async twins (History, CompleteSince, Window, ...) and its Design consumers (TrafficObservations.cs:20,25,31, SumTrafficCountsUseCase.cs:31 SettingsOf) await them; ListObservedExchanges becomes async with GET /traffic/exchanges binding the token. test: harness + traffic Api tests<br/>discovered: 287e025f9<br/>error: src/Foundry.Application/Traffic/TrafficObservations.cs:20,25,31 and SumTrafficCountsUseCase.cs:31: synchronous IObservedTraffic members and SettingsOf"]
  YTr2bA["[x] {YTr2bA} Traffic, sum counts async: SumTrafficCountsUseCase.HandleAsync awaits ITeamTrafficSettingsGateway.SettingsOfAsync (its line 31); the Catalogue projection pass that runs it (CatalogueComposition.cs:47-63, sync Action steps) becomes async with the Catalogue use cases it runs (ProjectCatalogue, ProjectApiExamples, ProjectApiOperations, ReadMicrocksExamples); CountingFoundry.cs:126 and CatalogueStateStorageSteps.cs:256 await. test: harness + Catalogue and counts features<br/>discovered: ecf3f7eb2<br/>error: src/Foundry.Api/Catalogue/CatalogueComposition.cs:58: CS1061 sum.Handle absent after the async conversion of SumTrafficCountsUseCase; the sum step cannot await inside a sync Action"]
  YTr2bB["[x] {YTr2bB} Traffic Published, async twins: IObservedTraffic gains ListAsync, ReceivedAfterAsync, OldestKeptAsync, TeamSpacesAsync, WindowAsync, implemented by TrafficObservations over the YTr1 port twins; ListObservedExchanges becomes ListAsync with GET /traffic/exchanges binding the token; the three Reqnroll steps await. test: harness + traffic Api tests<br/>discovered: ecf3f7eb2<br/>error: src/Foundry.Application/Traffic/TrafficObservations.cs: sync IObservedTraffic members only; ListObservedExchangesUseCase.cs: sync List"]
  YC2["[x] {YC2} Cli, async run: ICommandRun.RunAsync(CancellationToken) returns Task of int; TrafficCommand awaits FoundryInstance.ImportHarAsync; every command passes the token on; no command drops it. test: harness + Cli tests<br/>discovered: 287e025f9<br/>error: src/Foundry.Cli/ICommandRun.cs:12: int Run(CancellationToken), synchronous; src/Foundry.Cli/TrafficCommand.cs:20: foundry.ImportHar(...) synchronous"]
  YCg1["[ ] {YCg1} Contract governance ports and adapters, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IContractAuditsGateway, the audit store adapters. test: harness + adapter tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Shared/ContractAudits/IContractAuditsGateway.cs: synchronous"]
  YCg2["[ ] {YCg2} Contract governance use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): the use cases of ContractAudits, Shared/ContractAudits and Shared/Contract (about 13); ContractAudits endpoints, AuditCommand, CorrectionCommand. test: harness + Gherkin features + Api tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/ContractAudits: synchronous use cases"]
  YCg3["[ ] {YCg3} Contract governance, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YCg2: the sync members of Contract governance ports have no caller"]
  YCa1["[x] {YCa1} Catalogue ports and adapters, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IApiContractTextsGateway, IApiOperationsStoreGateway, ICatalogueStoreGateway, IMergedExamplesGateway, IProposedApisGateway, ITrafficDivergencesGateway. test: harness + adapter tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Catalogue: six gateways, all synchronous"]
  YCa2["[x] {YCa2} Catalogue use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): the eight Catalogue use cases (ProjectCatalogue, ReadCatalogue, SearchCatalogue, ReadApiOperation, ...); Catalogue endpoints. test: harness + Gherkin features + Api tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Catalogue: eight synchronous use cases"]
  YCa1b["[x] {YCa1b} Catalogue remaining ports, expand: async twins of IOperationTrafficGateway.CountedUntil, ICatalogueAudits.AuditOf, the six IProposedVersionSources members and the IOwnedApis members (Imported, Served, OfImported, OfRepository), each returning Task or ValueTask with a CancellationToken last; adapters TestDesignOperationTraffic, ContractGovernanceAudits, ProposedVersionSourcesReader and OwnedApis implement them with the async API (forge and Microcks reads through the YS3 twins, files and SQLite through YS1 and YS2, pure ones ValueTask.FromResult); the sync members stay until the contract leaf; test doubles implement the twins; a test calls each new async member. test: harness + adapter tests<br/>discovered: deeae8bed<br/>error: src/Foundry.Application/Catalogue/ProjectApiOperations/IOperationTrafficGateway.cs:12: CountedUntil is synchronous, no twin; src/Foundry.Application/Catalogue/ProjectCatalogue/ICatalogueAudits.cs:14: AuditOf is synchronous; src/Foundry.Application/Catalogue/ProjectCatalogue/IProposedVersionSources.cs:18-28: six synchronous members; src/Foundry.Application/Shared/Design/IOwnedApis.cs:13-21: synchronous members, owned by no leaf"]
  YCa2a["[x] {YCa2a} Catalogue six twinned use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port twins of YCa1, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Reqnroll bindings and tests await with TestContext.Current.CancellationToken; no CancellationToken.None (YT4): ReadApiChanges, ReadApiOperation, ReadCatalogue, ReadProposedContract, SearchCatalogue, ProjectApiExamples; Catalogue endpoints. WriteOperationContext stays synchronous when its wording port does no I/O. test: harness + Gherkin features + Api tests<br/>discovered: deeae8bed<br/>error: src/Foundry.Application/Catalogue/ReadCatalogue/ReadCatalogueUseCase.cs:30: the use case is synchronous; the six use cases with twinned ports have no async Handle"]
  YCa2b["[x] {YCa2b} Catalogue, async projection pass: ProjectCatalogueUseCase, ProjectApiOperationsUseCase, ProjectApiExamplesUseCase become async; RestApiIndicators and ProposedVersionPass await the async twins (AuditOfAsync, CountedUntilAsync, ServedAsync, the IProposedVersionSources twins); CatalogueProjectionLock gets an async variant over a SemaphoreSlim and an awaited file lock; CatalogueProjection.Project and CatalogueComposition.PassOf/StepsOf become async with the stopping token; SumTrafficCounts stays sync inside its async step. test: harness + Gherkin features + Api tests<br/>discovered: ce06b26e5<br/>error: src/Foundry.Api/Catalogue/CatalogueComposition.cs:47-63: sync Action steps"]
  YCa3["[x] {YCa3} Catalogue, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YCa2: the sync members of Catalogue ports have no caller"]
  YTc1["[x] {YTc1} Team context ports and adapters, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: the 13 gateways of Shared/TeamContext (ITeamFolderGateway, ITeamFolderFilesGateway, IMemoryJournalGateway, ITeamSetupsGateway, ...) and ISetupJournalGateway; DeclarationFiles awaits its reading with Task.WhenAny and the token instead of GetAwaiter().GetResult() (YT1 gap removed). test: harness + adapter tests<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/TeamContext/DeclarationFiles.cs:41-42: GetAwaiter().GetResult() on a file reading"]
  YTc2["[x] {YTc2} Team context use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): the use cases of TeamSpace, FirstLaunch and Shared/TeamContext (about 30); TeamSpace endpoints. test: harness + Gherkin features + Api tests. Revised during the leaf: the use cases with a synchronous consumer stay synchronous, FindRepositoryContracts (its forge port IRepositoryContractFilesGateway gets its async twin in YDe1), RetrieveAutomaticAcceptance and RetrieveConfidenceThreshold (their consumers are the synchronous Proposal ports ITeamAcceptanceRules and IConfidenceThresholds); the ten Published implementations of TeamSpace stay synchronous (their callers are Design and Proposal, synchronous); Cli calls none of these use cases; ITeamRepositoryReads gains SettingsOfAsync; the other use cases are async with Handle renamed HandleAsync and the others suffixed Async<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Shared/TeamContext: about 20 synchronous use cases"]
  YTc3["[ ] {YTc3} Team context, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YTc2: the sync members of Team context ports have no caller"]
  YDe1["[x] {YDe1} Design Microcks and repositories, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IMicrocksContractsGateway, IMicrocksServicesGateway, IRepositoryContractsGateway, IRepositoryContractFilesGateway, IRepositoryPullRequestsGateway, IWorkflowContractsGateway. test: harness + Microcks integration tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Shared/Design: six synchronous gateways to Microcks and the forges"]
  YDe2["[x] {YDe2} Design AI, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IAiEngineGateway, IAiOutputsGateway, IAiUsageJournalGateway; CopilotCliEngine and OpenAiCompatibleEngine await instead of GetAwaiter().GetResult() (YT1 gaps removed). test: harness + AI adapter tests. Revised during the leaf: the YT1 gap entries of CopilotCliEngine and OpenAiCompatibleEngine stay, as the synchronous Fill still waits on its async twin until the contract leaf (and the OpenAiCompatibleEngine constructor waits for the key file of its start, StartKey); FillAsync, WrittenAsync, UpdateAsync, RecordAsync, ReadAsync and TeamSpacesAsync never block; IAiEngineGateway.Enabled stays synchronous (it reads settings only); the OpenAiCompatibleEngine DefaultingACancellationToken gap stays (the shared key read is deliberately not cancelled by one caller)<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Ai/OpenAiCompatibleEngine.cs:121 and 257, CopilotCliEngine.cs:123: GetAwaiter().GetResult()"]
  YDe3["[x] {YDe3} Design files and journals, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IContractReaderGateway, IScenarioReaderGateway, IArazzoReaderGateway, IGeneratedDocumentWriterGateway, IApiExamplesWriterGateway, IAlgorithmDeclarationsGateway, IDivergenceDecisionJournalGateway, IPathDecisionJournalGateway, ISummedTrafficCountsGateway, ITeamDivergenceSettingsGateway, IWorkflowTeamInputsGateway, IReplicaTrafficCountsRepository. test: harness + adapter tests. Revised during the leaf: the four Team Published queries TeamWorkflowInputs reads (ITeamSpaceMappings, ITeamSpaceLinks, ITeamSpaceTransitions, ITeamSpaceSettings) stay synchronous (rule 4c), so their twins answer with ValueTask.FromResult over the sync reads; only Exchanges reads the async Traffic Published query (ListAsync). Their async conversion belongs to the Team Published wave. Sum and replica adapters keep the sync members until YDe7; the file adapters and the four SQLite adapters (two journals, two count stores) use the async API (ADO.NET for SQLite), the pure adapters return ValueTask.FromResult. <br/>discovered: 28e0438<br/>error: src/Foundry.Application/Design: synchronous file and journal gateways"]
  YDe4["[x] {YDe4} Design generation use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): InspectContract, Generate*, Propose*, LoadAlgorithmCatalog, ListAiEngines, ListAlgorithms. test: harness + generation features + Api tests. Revised during the leaf: only InspectContract became async (HandleAsync, awaits IContractReaderGateway.ReadAsync; the Api endpoints bind RequestAborted, the Reqnroll steps await with TestContext.Current.CancellationToken; RunPipelineGeneration builds the overview through ContractOverviewViewModel.Of instead of calling the use case, a thin duplication). The others stay synchronous: ProposeContractExamples, ProposeImportedApiExamples, ProposeRepositoryContractExamples, ProposeScenarioExamples, ProposeTrafficExamples and GenerateArazzoExamples submit through IProposalSubmissions (adapter over the synchronous SubmitProposalUseCase, Proposal wave) and read IGenerationSettings and IExampleGenerationReads.Settings (Team Published, synchronous by rule 4c), so AiGapFilling (IExampleGapFilling.Design, called by that same generation) keeps Fill, Record, Written and Update synchronous until a Proposal submission twin exists; LoadAlgorithmCatalog is called by a start-up factory of the composition root (a DI singleton, which cannot await); ListAlgorithms (IDisabledAlgorithms) and ListAiEngines (IAiEngineGateway.Enabled, IAiChoices) read synchronous Team settings ports; ProposeMicrocksTest reads ITrafficDesignSources (YDe5). Generate* has no use case left (deleted in U9f1, U9f2).<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Design: the generation use cases are synchronous"]
  YDe5["[ ] {YDe5} Design traffic use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): path patterns, divergences, coverage, traffic contracts, dictionary proposals. test: harness + traffic design features<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Design: the traffic use cases are synchronous"]
  YDe6["[ ] {YDe6} Design shared use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): the use cases of Shared/Design (ListTeamContracts, ListServedHosts, RetrieveImportedContract, Compose*Workflows, ...). test: harness + workflow features<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Shared/Design: synchronous use cases"]
  YDe7["[ ] {YDe7} Design, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YDe6: the sync members of the Design ports have no caller"]
  YTcP["[x] {YTcP} Team Published queries, expand: the TeamSpace Published interfaces consumed by Design and Proposal (ITeamSpaceSettings, ITeamSpaceMappings, ITeamSpaceLinks, ITeamSpaceTransitions, ITeamSpaceSkills, ITeamSpaceDiscards, ITeamSpaceContracts, ITeamSpaceAuditRules, ITeamSpaceRepositoryOwners, ITeamSpacePrimarySources, IGenerationSettings, IDisabledAlgorithms, IAiChoices, ITeamAcceptanceRules, IConfidenceThresholds) gain async twins with a CancellationToken last; the TeamSpace implementations await the async Team context ports (YTc1); RetrieveAutomaticAcceptance and RetrieveConfidenceThreshold become async; the sync members stay until YTc3. test: harness<br/>discovered: 4110e4b<br/>error: YDe4: the Design generation use cases read Team settings through synchronous Published queries<br/>Revised during the leaf: the twins are ValueTask members named Async; IInstanceBindings has no twin, so ITeamSpaceRepositoryOwners.OwnerOfAsync reads the in-memory bindings without waiting; the other downstream ports (IGherkinMappings, ITrafficMappings, ITeamSkills, ITeamDictionaries, IRepositoryOwners, ITeamValueDiscards, IDeclaredContractFiles, IAuditRuleChoices, IPrimarySources, IDeclaredRepositories) stay sync, they are not in the leaf and gain their twins with the Design and Proposal use cases that await them"]
  YDe4b["[x] {YDe4b} Design generation use cases, second pass: IProposalSubmissions gains an async twin over the async SubmitProposal (YPr4); ProposeContractExamples, ProposeImportedApiExamples, ProposeRepositoryContractExamples, ProposeScenarioExamples, ProposeTrafficExamples, GenerateArazzoExamples, AiGapFilling (FillAsync, RecordAsync, async outputs), ListAlgorithms and ListAiEngines become async and their callers follow (Api, Cli, Reqnroll); LoadAlgorithmCatalog stays sync while a DI factory calls it, or the factory moves to a hosted start-up step. test: harness + generation features + Api tests<br/>Revised during the leaf: ProposeContractExamples, ProposeImportedApiExamples, ProposeRepositoryContractExamples, ProposeScenarioExamples, ProposeTrafficExamples (HandleAsync), GenerateArazzoExamples (GenerateAsync), ListAlgorithms (HandleAsync) and ListAiEngines (ListAsync) are async, their Api endpoints bind the request token and the Reqnroll steps await; AiGapFilling gains DesignAsync (IExampleGapFilling.DesignAsync, awaiting FillAsync, RecordAsync, WrittenAsync, UpdateAsync and the new ITeamSkills.OfAsync), its sync Design stays for RunPipelineGeneration (YPg), as ExampleGenerations.Generate does; the ports gain twins where the use cases need them (IExampleGenerationReads.SettingsAsync, IOwnedApis.RequireChangeOfAsync, IRepositoryOwners.OwnerOfAsync, IGherkinMappings.OfAsync, IScenarioLinkSources.MappingsAsync and ReadAsync, ITeamSkills.OfAsync), adapters over the published async twins; the shared generation of the three Propose* use cases is plumbing duplicated in each (an async static would hold the ports in its state machine, rule Application_services_hold_no_port), the pure decisions stay in ExampleGenerations; ITeamRepositoryReads.BoundTo stays sync (in-memory bindings); ProposeTrafficExamples reads ITrafficDesignSources synchronously (YDe5); ProposeMicrocksTest stays sync for YDe5 (ITrafficDesignSources); LoadAlgorithmCatalog stays sync (start-up DI factory); no known-gap entry left the lists<br/>discovered: 4110e4b<br/>error: YDe4: the generation use cases submit through the synchronous IProposalSubmissions and read synchronous Team Published queries"]
  YPr5b["[ ] {YPr5b} Proposal delivery sources, expand and await: ITeamFolderRevisionSources (with TeamFolderRevisions and its edit classes), IContractTrafficUpdates, IContractCorrectionAnswers, IProposedCompatibility, ITrafficContractConsolidation, IContractLinkProposals, IDeliveryChecks, IDeliverySources gain async twins with a CancellationToken last; the delivery use cases made async by YPr5 await them instead of their sync members. test: harness + delivery features + Api tests<br/>discovered: 19f6439<br/>error: YPr5: the async delivery use cases still call these sources synchronously"]
  YPr1["[x] {YPr1} Proposal repositories, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IProposalRepository and IProposedContractRepository (Domain, allowed by YT3), FileProposalStore awaits Task.Delay(retry, token) for its lock (YT1 gap removed), SQLite stores through YS2. test: harness + storage integration tests. Revised during the leaf: the YT1 gap entry of FileProposalStore stays, as the synchronous Save still waits Task.Delay on its lock until the contract leaf (Known_gaps_all_still_break_their_rule); FindAsync, SaveAsync and AllInAsync of the three kinds of store never block; the in-process lock of FileProposalStore is now the shared StoreFiles.InProcess SemaphoreSlim gate (sync and async paths exclude each other), so ForgetSubmittedBefore also takes it and no longer removes the gate entry<br/>discovered: 28e0438<br/>error: src/Foundry.Infrastructure/Proposal/FileProposalStore.cs:351: Task.Delay(LockRetry, time).GetAwaiter().GetResult()"]
  YPr2["[x] {YPr2} Proposal forges and Microcks, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IPullRequestForgeGateway, IPullRequestMergesGateway, IPullRequestLanguagesGateway, IMicrocksExamplesGateway, IMicrocksReadingStoreGateway, IProposedContractSpacesGateway. test: harness + forge integration tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Proposal: synchronous forge and Microcks gateways<br/>Revised during the leaf: FileProposedContractStore.TeamSpacesAsync lists the team folders at once (listing a directory has no async form in .NET, the token is checked first); the forge twins check the forge, the description length and the installation in shared helpers, and the sync and async paths share the paths, the bodies and the interpretation of every answer."]
  YPr3["[x] {YPr3} Proposal journals and archives, expand: each port gains an async twin returning Task or ValueTask with a CancellationToken last, its adapter implements it with the async API (no blocking); the sync member stays until the contract leaf; adapter tests call the async member; YT2 green: IDecisionJournalGateway, IContractChangeJournalGateway, IDeliveredExamplesJournalGateway, IKeptProposalsGateway, IArchiveWriterGateway. test: harness<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Proposal: synchronous journal gateways"]
  YPr4["[x] {YPr4} Proposal review use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): SubmitProposal, Retrieve and List proposals, Accept, Reject, Correct, Approve items. test: harness + review features + Api tests. Revised during the leaf: SubmitProposalUseCase gains HandleAsync but keeps its synchronous Handle (sync saves, same team rule delegate), as the Design generation use cases submit through the synchronous IProposalSubmissions until YDe4b; IProposalSubmissions gains the async twin SubmitAsync over HandleAsync, and IUnitOfWork gains CommitAsync (both adapters and both test doubles); the team rule of SubmitProposal stays the synchronous AcceptAutomatically.Handle until YPr6; RetrieveWithdrawal, RetrieveAutomaticMerge and the other automation, delivery and Open*/Preview*/Download* use cases stay synchronous for YPr5 and YPr6; the Cli needs no change (it calls none of these use cases except the synchronous submission); no known-gap entry left the lists (SubmitProposal still breaks CQS); the generation endpoints and the cancel-acceptance endpoint bind the request token through the shared ProposalEndpoints.Review<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Proposal: 46 synchronous use cases"]
  YPr5["[x] {YPr5} Proposal delivery use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): Open*PullRequest, Preview*, Download*, ExportDelivery, CheckDelivery, ReportOperationCoverage. test: harness + delivery features<br/>Revised during the leaf: OpenPullRequest, OpenContractCorrectionPullRequest, OpenContractUpdatePullRequest, OpenTeamFolderPullRequest, PreviewContractCorrection, PreviewContractUpdate, PreviewTeamFolderChange (HandleAsync or PreviewAsync), PreviewDelivery, DownloadExamplesArchive, DownloadTrafficContract (DownloadAsync), PreviewTrafficContract (PreviewAsync), CheckDelivery, ExportDelivery and ReportOperationCoverage are async over the existing twins (FindAsync, SaveAsync, CommitAsync, OpenAsync, PackAsync, SettingsOfAsync, OwnerOfAsync, OfAsync); IRepositoryOwners (Proposal) gains OwnerOfAsync over the published twin; CheckDelivery, ExportDelivery and ReportOperationCoverage keep their synchronous Handle for RunPipelineGeneration (YPg); PreviewScenarioWorkflows, PreviewTrafficWorkflows, DownloadScenarioWorkflow, DownloadTrafficWorkflow and DownloadContractLinks stay synchronous (they only read the Design composition ports IScenarioWorkflowComposition and ITrafficWorkflowComposition, async with YDe6, and have no async twin to await); the other ports stay sync until their owner leaf (ITeamFolderRevisionSources, IContractTrafficUpdates, IContractCorrectionAnswers, ITrafficContractConsolidation, the journals, IDeliveryChecks, the automaticMerge delegate for YPr6); the async state machines may not hold ports (rule Application_services_hold_no_port), so CorrectionPullRequests and TeamFolderChanges are sync statics (BaseOf, Delivery, Prepare) and the use cases await the ports; the command endpoints (pull requests, the traffic contract preview that proposes) bind IHostApplicationLifetime.ApplicationStopping, the query endpoints bind the request token; no known-gap entry left the lists<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Proposal: the delivery use cases are synchronous"]
  YPr6["[ ] {YPr6} Proposal automation use cases, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): AcceptAutomatically, CancelAutomaticAcceptance, MergeAutomatically, ForgetExpiredProposals and the rest of Proposal. test: harness + automation features<br/>discovered: 28e0438<br/>error: src/Foundry.Application/Proposal: the automation use cases are synchronous"]
  YPr7["[ ] {YPr7} Proposal, contract: the sync port members and their sync adapter code are deleted; the build proves no caller is left. test: harness<br/>discovered: 28e0438<br/>error: after YPr6: the sync members of the Proposal ports have no caller"]
  YPg["[ ] {YPg} Pipeline generation, the use cases become async (HandleAsync with a CancellationToken last), await the async port members, and their callers follow in the same commit: Api endpoints bind a CancellationToken parameter (RequestAborted), Cli commands pass the Ctrl+C token of YC1, Reqnroll bindings await; no CancellationToken.None (YT4): RunPipelineGenerationUseCase, or the Cli GenerationPipeline once F1 has dissolved it, awaits the Design and Proposal use cases with the Ctrl+C token. test: harness + foundry generate tests<br/>discovered: 28e0438<br/>error: src/Foundry.Application/PipelineGeneration/RunPipelineGeneration/RunPipelineGenerationUseCase.cs:64: Run is synchronous"]
  G --> Y
  Y --> YT1
  Y --> YT2
  Y --> YT3
  Y --> YT4
  Y --> YC1
  YC1 -.requires.-> YT4
  Y --> YS1
  YS1 -.requires.-> YT2
  Y --> YS2
  YS2 -.requires.-> YT2
  Y --> YS3
  YS3 -.requires.-> YT2
  Y --> YTr1
  YTr1 -.requires.-> YT2
  YTr1 -.requires.-> YS1
  Y --> YTr2
  YTr2 -.requires.-> YTr1
  YTr2 -.requires.-> YC1
  Y --> YTr3
  YTr3 -.requires.-> YTr2
  YTr3 --> YTr2b
  YTr2b --> YTr2bA
  YTr2b --> YTr2bB
  YTr2b -.requires.-> YDe5
  YTr2bA -.requires.-> YCa2
  YTr3 --> YC2
  Y --> YCg1
  YCg1 -.requires.-> YT2
  YCg1 -.requires.-> YS1
  YCg1 -.requires.-> YTr2bA
  Y --> YCg2
  YCg2 -.requires.-> YCg1
  YCg2 -.requires.-> YC1
  Y --> YCg3
  YCg3 -.requires.-> YCg2
  Y --> YCa1
  YCa1 -.requires.-> YT2
  YCa1 -.requires.-> YS2
  YCa1 -.requires.-> YS3
  YCa1 -.requires.-> YTr2bB
  Y --> YCa1b
  Y --> YCa2a
  Y --> YCa2
  YCa2 -.requires.-> YCa1
  YCa2 -.requires.-> YCa1b
  YCa2 -.requires.-> YCa2a
  YCa2 -.requires.-> YC1
  YCa1b -.requires.-> YS2
  YCa1b -.requires.-> YS3
  YCa2a -.requires.-> YCa1
  YCa2 --> YCa2b
  YCa2b -.requires.-> YCa2a
  Y --> YCa3
  YCa3 -.requires.-> YCa2
  Y --> YTc1
  YTc1 -.requires.-> YT2
  YTc1 -.requires.-> YS1
  YTc1 -.requires.-> YTr2bA
  Y --> YTc2
  YTc2 -.requires.-> YTc1
  YTc2 -.requires.-> YC1
  Y --> YTc3
  YTc3 -.requires.-> YTc2
  Y --> YDe1
  YDe1 -.requires.-> YT2
  YDe1 -.requires.-> YS3
  YDe1 -.requires.-> YTr2bA
  Y --> YDe2
  YDe2 -.requires.-> YDe1
  Y --> YDe3
  YDe3 -.requires.-> YDe1
  YDe3 -.requires.-> YS1
  Y --> YDe4
  YDe4 -.requires.-> YDe2
  YDe4 -.requires.-> YDe3
  YDe4 -.requires.-> YC1
  Y --> YDe5
  YDe5 -.requires.-> YDe4
  Y --> YDe6
  YDe6 -.requires.-> YDe5
  Y --> YDe7
  YDe7 -.requires.-> YDe6
  Y --> YPr1
  YPr1 -.requires.-> YT2
  YPr1 -.requires.-> YT3
  YPr1 -.requires.-> YS1
  YPr1 -.requires.-> YS2
  YPr1 -.requires.-> YTr2bA
  Y --> YPr2
  YPr2 -.requires.-> YPr1
  YPr2 -.requires.-> YS3
  Y --> YPr3
  YPr3 -.requires.-> YPr1
  Y --> YPr4
  YPr4 -.requires.-> YPr2
  YPr4 -.requires.-> YPr3
  YPr4 -.requires.-> YC1
  Y --> YPr5
  YPr5 -.requires.-> YPr4
  Y --> YPr6
  YPr6 -.requires.-> YPr5
  Y --> YPr7
  YPr7 -.requires.-> YPr6
  Y --> YPg
  YPg -.requires.-> YDe4
  YPg -.requires.-> YPr5
  Y --> YPr5b
  YPr5b -.requires.-> YPr5
  YPr7 -.requires.-> YPr5b
  Y --> YTcP
  YTcP -.requires.-> YTc2
  Y --> YDe4b
  YDe4b -.requires.-> YDe4
  YDe4b -.requires.-> YTcP
  YDe4b -.requires.-> YPr4
  YDe7 -.requires.-> YDe4b
  YTc3 -.requires.-> YTcP
  YPr4 -.requires.-> YTcP
  YTc3 -.requires.-> YDe7
  YTc3 -.requires.-> YPr7
  class Y,YT1,YT2,YT3,YT4,YC1,YS1,YS2,YS3,YTr1,YTr2,YTr3,YTr2b,YTr2bA,YTr2bB,YC2,YCg1,YCg2,YCg3,YCa1,YCa1b,YCa2a,YCa2b,YCa2,YCa3,YTc1,YTc2,YTc3,YDe1,YDe2,YDe3,YDe4,YDe5,YDe6,YDe7,YPr1,YPr2,YPr3,YPr4,YPr5,YPr6,YPr7,YPg,YTcP,YDe4b,YPr5b observed
  %% harness: dotnet build Foundry.slnx -c Release; dotnet test --project tests/Foundry.UnitTest -c Release; dotnet test --project tests/Foundry.IntegrationTest -c Release (Docker); each leaf removes from UseCaseKnownGaps the entries that stop breaking (Known_gaps_all_still_break_their_rule)
  %% no-golden-master: the Gherkin suites, the unit tests and the architecture tests are the harness (all green on main)
```
