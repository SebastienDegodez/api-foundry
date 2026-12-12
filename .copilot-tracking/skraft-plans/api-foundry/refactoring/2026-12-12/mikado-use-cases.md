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
  U1["[ ] {U1} Port for repository owners: ApiOwnership, ApiChangeRights, MergeEligibility, OwnedAudits take IdentifyRepositoryOwner<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U1
  class U1 observed
  U2["[ ] {U2} Port for declared contract files: ListTeamContracts, RetrieveTeamContract, OwnedAudits take RetrieveDeclaredContractFiles<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U2
  class U2 observed
  U3["[ ] {U3} Port for observed traffic in Design: TrafficFlows, PathPatterns, TrafficCandidates, ListDictionaryProposals take ListObservedExchanges, RetrieveTrafficMappings, RetrieveObservationWindow<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U3
  class U3 observed
  U4["[ ] {U4} Port for team contracts in Design and ContractAudits: TrafficFlows, PathPatterns, ListServedHosts, AuditContracts, ListContractSources take ListTeamContracts<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U4
  class U4 observed
  U5["[ ] {U5} Ports for team settings: Generate*, ListAiEngines, ListAlgorithms, ScenarioLinks, PathPatterns, ListDictionaryProposals, DiscardObservedValue, TeamRulesets, OwnedAudits, ListContractSources take Team context use cases<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
  U --> U5
  class U5 observed
  U6["[ ] {U6} Port for submitting a proposal: GenerateExamples, GenerateExamplesFromScenarios, GenerateArazzoExamples, ProposeTrafficExamples take SubmitProposal<br/>discovered: 9665ef6<br/>error: tests/Foundry.IntegrationTest/Architecture/ArchitectureTests.cs:77: UseCaseKnownGaps.TakingAUseCase, reach listed by the naive run"]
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
  %% no-golden-master: the Gherkin suites, the unit tests and the architecture tests are the harness (all green on main)
```
