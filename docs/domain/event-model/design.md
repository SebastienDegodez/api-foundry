# Event model — Test design

Context: Test design (`design`, Core). Tactical design: [docs/architecture/design.md](../../architecture/design.md).
Test design holds no aggregate: it reads a contract, designs examples and submits them to Proposal and decision through its open host service (`SubmitProposal`, which raises `ProposalSubmitted`).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | PRD |
| --- | --- | --- |
| [Contract inspection](contract-inspection/README.md) | `InspectContract` (Query) | E1.1, E1.11 |
| [Nominal examples](nominal-examples/README.md) | `GenerateExamples` | E1.1, E1.5 |
| [Team space](team-space/README.md) | `GenerateExamples` refused without the team's seed | E1.7 |
| [Declared errors and constraint negatives](declared-errors/README.md) | `GenerateExamples` (techniques `declared-error`, `constraint-negative`) | E1.2, E1.17 |
| [Boundary values and equivalence partitions](boundary-values-and-partitions/README.md) | `LoadAlgorithmCatalog` (Query, at start-up), `GenerateExamples` with `Techniques` | E1.2, E1.12, §8 |
| [LLM simulation](llm-simulation/README.md) | `GenerateExamples` on an OpenAI-compatible contract | E1.2, E1.4 |
| [Value resolution](value-resolution/README.md) | `GenerateExamples` with traced values | E1.7, E1.8, E1.16, §9 |
| [Gherkin scenarios](gherkin-scenarios/README.md) | `GenerateExamplesFromScenarios`, `TraceScenarios` (Query) | E1.3, §9 rank 2 |
| [Team dictionaries](team-dictionaries/README.md) | `GenerateExamples` with rank 3 dictionaries | E1.1, E1.8 |
| [Delivery preview and checks](delivery-preview/README.md) | `GenerateExamples`, `GenerateExamplesFromScenarios` submit the contract they read with the proposal, for the checks | E1.10 |
| [Contracts imported in Microcks](microcks-contracts/README.md) | `ListImportedApis` (Query), `RetrieveImportedContract` (Query) | E1.1, §11 Tests |
| [Contracts read in git repositories](repository-contracts/README.md) | `RetrieveRepositoryContract` (Query) | E1.1, §11 Tests |
| [Pipeline generation](pipeline-generation/README.md) | `InspectContract` (Query), `GenerateExamples`, `RetrieveImportedContract` (Query), chained by the CLI | E1.6 |
| [First launch](first-launch/README.md) | `FindRepositoryContracts` (Query) | E5.6, §11 Isolation |
| [Contract audit](contract-audit/README.md) | `ListTeamContracts` (Query of the open host service `application.design.api`, from Contract governance): the contracts of a team space in Microcks and in its repository | E1.9, §11 Isolation |
| [Contract correction](contract-correction/README.md) | `RetrieveTeamContract` (Query of the open host service `application.design.api`, from Contract governance): one contract of a team space as its source holds it now | E1.9, E1.15, §11 Isolation |
| [Traffic reception](traffic-reception/README.md) | `ListTrafficCandidates` (Query), `ProposeTrafficExamples` (Command, through `SubmitProposal`): the exchanges of a team space (`ListObservedExchanges`, Traffic observation) as candidate examples of the technique `traffic`; refusals `TrafficCandidatesNotFound`, `ApiOwnedByAnotherTeam` | E2.3, E2.7 |
| [HAR import](har-import/README.md) | `ListServedHosts` (Query of the open host service `application.design.api`, for Traffic observation's import): the hosts the contracts of a team space are served at | E2.17 |
| [Traffic deduplication](traffic-deduplication/README.md) | `ListTrafficCandidates` (Query), `ProposeTrafficExamples` (Command): `traffic.dedup v1`, one candidate per class of the calls of an operation, with the calls it stands for; a value outside the contract a class of its own, noted `OutsideContract` | E2.16, E1.12 |
| [Unstable and masked fields](unstable-and-masked-fields/README.md) | `ListTrafficCandidates` (Query): an unstable response field of a class (dates, UUID, nonces changing from call to call) written as a Microcks expression, origin `microcks expression`; `ProposeTrafficExamples` (Command): a masked body value replaced through the chain of §9 (`RetrieveGenerationSettings`, Team context, asked only then), else noted `MaskedValueToComplete` | E2.14, E2.15, §9 |
| [Flow binding](flow-binding/README.md) | `BindTrafficFlows` (Query): each flow of a team space bound to one API by its `service.name`, a Microcks label `foundry-service-name`, then a line of `.foundry/mappings.yaml` (`RetrieveTrafficMappings`, Team context), only to the team's own or a common API, else listed unmatched; `ListTrafficCandidates` takes a bound flow's exchanges only for its API, an unmatched flow's by their path as before | E2.4, §14, §11 Isolation |
| [Field divergences](field-divergences/README.md) | `ListFieldDivergences` (Query): each contract the team owns or shares compared with the calls of its flows, field by field, by the traffic table of `diff.classifier v1` (the rule catalogue: breaking or not, error, warning or info), with the proportion of calls and the evidence traces; an operation never called is never listed | E2.9, E2.10, E2.11, §11 Isolation, §11 Données |
| [API ownership](api-ownership/README.md) | `ListImportedApis` (Query: every API with its owner and labels), `ProposeImportedApiExamples` (Command, through `GenerateExamples`), `ApiOwnership` and `TeamContract.Owner` (open host service); refusal `ApiOwnedByAnotherTeam` | §11 Isolation, E1.1, E1.5 |
| [Path patterns](path-patterns/README.md) | `ListPathPatterns` (Query, `path.naming v1`), `ConfirmPathPattern`, `CorrectPathPattern` (Commands, event `PathPatternDecided` in the `PathDecisionJournal`); refusals `PathPatternNotFound`, `PathPatternInvalid`, `PathCorrectionInvalid` | E2.8, E2.12, §8 |
| [Contract from traffic](contract-from-traffic/README.md) | `ConsolidateTrafficContract` (Query of the open host service `application.design.api`): the OpenAPI 3.1 of one unmatched flow, its paths the confirmed patterns, its bodies deduced by `schema.inference v1` (required, optional, type conflicts flagged, never decided), no observed value; refusals `TrafficFlowNotFound`, `TrafficFlowBound` | E2.4, §8, E2.12, §11 Données |
| [Contract coverage by traffic](contract-traffic-coverage/README.md) | `MeasureContractCoverage` (Query): each contract the team owns or shares against the calls of its flows, in both directions: the documented operations no call matched in the window (« not observed », never an alert), the operations a bound flow called that the contract does not document (their pattern, their calls, the action « propose the addition »), the query parameters its operations do not declare (their calls); value-like and credential names never listed | E2.18, E2.10, §11 Isolation and Données |
| [AI gap filling](ai-gap-filling/README.md) | `GenerateExamples`: the gaps of a design asked once to the AI the team space chose (`AiEngine`), its checked answers resolved at rank 6, the examples holding them in the flagged `*.ai-examples.yaml`; `ListAiEngines` (Query) | E4.4, E4.5, §9 |
| [Coverage by operation and technique](coverage/README.md) | `GenerateExamplesFromScenarios` submits a note `UncoveredScenario` per scenario nothing links; `InspectContract` (Query) gives the coverage its operations | E5.2, E1.3 |

Refusals shared by every generation: `ContractNotSupported`, `ContractWithoutOperation`, `DuplicateOperation` ([contract inspection](contract-inspection/README.md)), `SeedMissing`, `ExamplesModeNotSupported`, `DictionaryNotReadable` (passed on from Team context). None submits a proposal.
