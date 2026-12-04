# Event model — Team context

Context: Team context (`teamcontext`, Supporting). Tactical design: [docs/architecture/teamcontext.md](../../architecture/teamcontext.md).
Team context reads the `.foundry/` folder of one team space; only the first launch writes it (`SetUpTeamSpace`, event `TeamSpaceSetUp`). The team memory keeps what it learns in its own journal, never in that folder (events `LearnedValueConfirmed`, `LearnedValueDiscarded`). Every query takes the caller's `TeamSpaceId` and reads only that team space's folder (§11 Isolation).

The detailed behaviour lives in one folder per feature:

| Feature | Queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Team space](team-space/README.md) | `RetrieveTeamSettings`, `RetrieveGenerationSeed` (from Test design) | `TeamSettings`, `GenerationSeed` | E1.7, §10, §11 Languages |
| [Value resolution](value-resolution/README.md) | `RetrieveGenerationSettings` (from Test design) | `GenerationSettings` (seed, examples mode, language) | E1.7, E1.16 |
| [Team dictionaries](team-dictionaries/README.md) | `ListDictionaries`, `RetrieveGenerationSettings` (with the dictionaries) | `DictionaryList`, `GenerationSettings.Dictionaries` | E1.1, §11 Isolation |
| [Gherkin scenarios](gherkin-scenarios/README.md) | `RetrieveGherkinMappings` (from Test design) | `MappedScenarios` | E1.3, §14 |
| [Contracts read in git repositories](repository-contracts/README.md), [Pull request delivery](pull-request-delivery/README.md) | `RepositoryAccess` (from Test design and Proposal and decision) | whether the team space allows the repository | E1.1, E1.5, §11 Isolation |
| [First launch](first-launch/README.md) | `RetrieveTeamSetup`, `SetUpTeamSpace` (Command, event `TeamSpaceSetUp`), `RepositoryDeclaration` (from Test design) | `SetupOverview` | E5.6, §10, §11 Isolation |
| [Contract audit](contract-audit/README.md) | `RetrieveDeclaredContractFiles` (from Test design) | `DeclaredContractFiles` (the repository and pattern of the first launch) | E1.9, E5.6 |
| [Contract correction](contract-correction/README.md) | `RetrieveDeclaredContractFiles`, `RepositoryDeclaration` (from Test design), `RepositoryAccess` (from Proposal and decision) | `DeclaredContractFiles` | E1.9, E2.4, §11 Isolation |
| [Team audit rules](team-audit-rules/README.md) | `RetrieveAuditRuleChoices` (from Contract governance) | `AuditRuleChoices` (version, sets, levels of `.foundry/rules/audit.yaml`) | E1.18, FR-118 |
| [API ownership](api-ownership/README.md) | `IdentifyRepositoryOwner` (from Test design), gateway `InstanceBindings` | `ApiOwner` (shared kernel: the owner teams, none for a common API) | §11 Isolation, E5.6 |
| [Divergence follow-up](divergence-follow-up/README.md) | none: Test design's gateway `TeamDivergenceSettings` reads the block `divergences` of the team space's own `.foundry/config.yaml`, implemented by the team folder adapter | `DivergenceHandling` (mode, overrides per API, update mode, rule treatments) | E2.6, E2.10, E2.13, §10 |
| [Path patterns](path-patterns/README.md) | `RetrieveTeamDictionaries` (from Test design) | `DictionaryValues` (name, field, values) | E2.8 |
| [Unstable and masked fields](unstable-and-masked-fields/README.md) | `RetrieveGenerationSettings` (from Test design, only when a traffic candidate holds a masked value) | `GenerationSettings` (seed, examples mode, language, dictionaries) | E2.15, E1.7 |
| [Flow binding](flow-binding/README.md) | `RetrieveTrafficMappings` (from Test design), `RetrievePrimarySource` (from Contract governance), gateways `TeamTrafficMappings` (section `traffic` of `mappings.yaml`) and `TeamContractSources` (`sources.primary` of `config.yaml`) | `MappedFlows`, `PrimarySource` (shared kernel) | E2.4, §10, §14 |
| [Contract from traffic](contract-from-traffic/README.md) | `RetrieveTeamDictionaries` (unchanged), read by Test design to name the path parameters, as for [path patterns](path-patterns/README.md) | `DictionaryValues` | E2.8, E2.4 |
| [Workflows from Gherkin scenarios](scenario-workflows/README.md) | `RetrieveGherkinMappings` (unchanged), read by Test design for the step pattern of each step of a workflow; `.foundry/mappings.yaml` read as no mapping when it is larger than 1 MiB, outside the team space's folder or unreadable; `RetrieveTeamLinks` (from Test design), gateway `TeamLinkFiles` (`.foundry/dictionaries/links.yaml`, left out of the value dictionaries) | `MappedScenarios`, `TeamLinks` | E3.1, E3.4, §14 |
| [Workflows from correlated traffic](traffic-workflows/README.md) | `RetrieveTeamLinks` (unchanged), read by Test design to chain the steps of a workflow from traffic | `TeamLinks` | E3.4 |
| [Resource lifecycle](resource-lifecycle/README.md) | `RetrieveTeamTransitions` (from Test design), gateway `TeamTransitionFiles` (`.foundry/dictionaries/transitions.yaml`, left out of the value dictionaries) | `TeamTransitions` | E3.5, §14 |
| [AI gap filling](ai-gap-filling/README.md) | `RetrieveAiChoice` (from Test design), gateway `TeamAiChoices` (key `ai` of `config.yaml`) | `AiChoice` | E4.5 |
| [Team memory](team-memory/README.md) | `RememberCorrection` (Command from Proposal and decision, event `LearnedValueConfirmed`), `RetrieveTeamMemory`, `DiscardLearnedValue` (Command, event `LearnedValueDiscarded`), `ReviseTeamFolder` (a memory file), `RetrieveGenerationSettings` (with the memory files), gateway `MemoryJournal` | `TeamMemoryOverview`, `TeamFolderRevision`, `GenerationSettings.Memory` | E4.2, H1, §9 rank 4, §11 Isolation |
| [Dictionary values from traffic](traffic-dictionary-values/README.md) | `RetrieveTeamDictionaries` (unchanged), `RetrieveDiscardedValues` and `DiscardTeamValue` (published, from Test design; event `LearnedValueDiscarded` in the memory journal), `ReviseTeamFolder` (a value added to a dictionary) | `DiscardedValues`, `TeamFolderRevision` | E4.7, §11 Isolation |
| [Team skills and agents](team-skills/README.md) | `RetrieveTeamSkills` (from Test design), `ListTeamSkills`, gateway `TeamSkillFiles` (`.foundry/skills/` of the company and of the team space) | `TeamSkills`, `TeamSkillList` | E4.1, §10, §11 Isolation |
| [Team folder editing](team-folder-editing/README.md) | `RetrieveTeamFolder`, `ReviseTeamFolder` (from Proposal and decision) | `TeamFolderOverview`, `TeamFolderRevision` | E5.3, §10, §11 Isolation |
| [Confidence score](confidence-score/README.md) | `RetrieveConfidenceThreshold` (from Proposal and decision): the key `confidenceThreshold` of `config.yaml`, 0.80 when absent or written wrongly | `ConfidenceThreshold` | E4.3, E5.3, §11 Isolation |

Refusals: `SeedMissing`, `LearnedValueNotFound`, `MemoryFileNotReadable`, `ExamplesModeNotSupported`, `DictionaryNotReadable`, `DictionaryNotFound`, `DictionaryLineEmpty`, `ConfidenceThresholdInvalid`, and for the first launch `TeamSpaceConfiguredInRepository`, `DeliveryChannelNotSupported`, `MicrocksAddressInvalid`, `ContractFilePatternInvalid`, `RepositoryNotReached`; none changes state or raises an event.
