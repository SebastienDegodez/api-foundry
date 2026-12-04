# Tactical design — Team context

Context: Team context (`teamcontext`, Supporting). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/teamcontext.md](../domain/event-model/teamcontext.md), an index of the features (one folder each).

Team context reads what a team keeps in the `.foundry/` folder of its repository (PRD §10) and hands it to the contexts that generate. The team's folder is the source of truth: Foundry stores nothing of it, so the context holds **no aggregate and no repository**. The one state it keeps of its own is the team memory (E4.2, PRD H1): the values a team learned while reviewing, appended to a journal of the team space (`MemoryJournal`), never to its folder; a value reaches the folder, `.foundry/memory/`, only by the pull request a person opens (§ Team memory). The one write is the first launch of a stand-alone team space (E5.6): it records the person's choices in that same folder, once per launch, with no invariant across successive changes, so it needs no aggregate either. In story #32 it reads the seed and the PR language of `.foundry/config.yaml` (E1.7), in story #16 the examples mode (key `examples`, E1.16) and the names of the dictionaries under `.foundry/dictionaries/` (§11 Isolation), in story #18 the section `gherkin` of `.foundry/mappings.yaml` (E1.3, §14), in story #55 the content of those dictionaries (E1.1); everything it reads belongs to one team space.

## Where the team folder comes from

Until a story reads `.foundry/` from the forge, each team space has a local folder on the instance: `<team spaces directory>/<team space>/.foundry/`, the directory set by the configuration property `foundry.team-spaces.directory` of `foundry-app`. The `TeamFolder` gateway reads it; a later forge reader implements the same gateway. A team space without folder, or a folder without `config.yaml`, reads as a configuration without seed, in the default PR language, with no dictionary.

## Value objects

Immutable records, equal by value, validated in their constructor (CONTRIBUTING.md § Where code belongs).

| Value object | Package | Holds | Rule it guards | PRD |
| --- | --- | --- | --- | --- |
| `Seed` | `domain.shared` | the seed as written in the configuration (`4211`) | Not blank. Shared kernel: Team context reads it, Test design's generators will draw from it (E1.7). | E1.7 |
| `TeamConfiguration` | `domain.teamcontext` | an optional `Seed`, the `PrLanguage`, the `ExamplesMode` | A generation asks it for its seed: without one it refuses with `SeedMissing`, naming the file `.foundry/config.yaml` and the key `seed` (AC-03). | E1.7, E1.16, §10 |
| `ExamplesMode` | `domain.shared` | one of `required-only`, `complete` (key `examples`) | `complete` when the configuration names none; any other value is refused with `ExamplesModeNotSupported`. Shared kernel: Team context reads it, Test design applies it (story #16). | E1.16 |
| `PrLanguage` | `domain.teamcontext` | one of `fr`, `en` | The languages of PRD §11 Languages; `en` when the configuration names none. Any other value is refused with `PrLanguageNotSupported`. | §11 Languages |
| `DictionaryName` | `domain.teamcontext` | the dictionary file name (`iban-fr.csv`) | Not blank. | §10, §11 Isolation |
| `TeamDictionary` | `domain.teamcontext` | its `DictionaryName`, the field it targets (`name`), its values as text in file order | A field that is not blank and at least one value, else `DictionaryNotReadable` naming the file (story #55). | E1.1, §10 |
| `TeamSetup` | `domain.teamcontext` | the `ContractSource` and the `DeliveryPlan` chosen at the first launch | Answers whether the space works without Microcks and whether its delivery needs the GitHub App. | E5.6 |
| `ContractSource` | `domain.teamcontext` | the `RepositoryName` (shared kernel) and the `ContractFilePattern` (shared kernel) of the team's contracts | Both valid, by their own rules. | E5.6, E1.1 |
| `DeliveryPlan` | `domain.teamcontext` | the `DeliveryChannel` and, when connected, the `MicrocksLink` | Without a `MicrocksLink`, the space works without Microcks. | E5.6 |
| `DeliveryChannel` | `domain.teamcontext` | one of `pull-requests`, `zip` | Any other value is refused with `DeliveryChannelNotSupported`; only `pull-requests` requires the GitHub App. | E5.6, E1.5 |
| `MicrocksLink` | `domain.teamcontext` | the Microcks address and its `ServiceAccount` | An absolute `http` or `https` URL, else `MicrocksAddressInvalid`. | E5.6 |
| `ServiceAccount` | `domain.teamcontext` | the name of Microcks' read-only service account (`foundry-reader`) | Not blank, else `MicrocksAddressInvalid`. | E5.6 |
| `RepositoryScope` | `domain.teamcontext` | a forge and either one repository (`payments/order-api`) or every repository of an owner (`payments/*`) | Valid repository or owner names of the forge; covers a `RepositoryName` of the same forge, exactly or by owner. | E5.6, §11 Isolation |
| `BoundRepositories` | `domain.teamcontext` | the `RepositoryScope` values an administrator bound to one team space, a first-class collection | None by default; a repository outside every scope is refused with `RepositoryNotReached` (shared kernel). | E5.6, §11 Isolation |
| `SetupAuthor` | `domain.teamcontext` | the name of the person who ran a first launch, the OIDC principal | Not blank. | E5.6, §11 Audit |
| `SetupState` | `domain.teamcontext` | one of first launch (no `config.yaml`), set up (a `config.yaml` written by a first launch), configured in the repository (a `config.yaml` without the key `setup`) | A first launch runs only in the first two states, else `TeamSpaceConfiguredInRepository`. | E5.6, §10 |
| `DictionaryText` | `domain.teamcontext` | the text of a dictionary as a person edited it | No blank line: the first one is refused with `DictionaryLineEmpty`, naming the dictionary and the line number from 1; the end of the last line is not a line (E5.3). | E5.3 |
| `ConfidenceThreshold` | `domain.teamcontext` | the team's confidence threshold, written with two decimals (`0.80`) | A decimal from 0 to 1 with at most two decimals, else `ConfidenceThresholdInvalid` naming the text; `0.80` when the configuration names none. | E4.3, E5.3 |
| `ConfigurationText` | `domain.teamcontext` | the text of `.foundry/config.yaml` | Reads the top-level key `confidenceThreshold`; a revision replaces only that line, or adds it at the end, every other line kept byte for byte. | E5.3, §10 |
| `MemoryField` | `domain.teamcontext` | the field a value is learned for (`customer.id`) | Learned from a corrected path without its place in the example (`request.body.`, `response.body.`, `request.parameters.`) nor its array indexes; at most 128 characters, segments of letters, digits, `_` and `-` separated by `.`, else nothing is learned or found; tells whether its name names a credential (`password`, `secret`, `token`, `apikey`, `authorization`, `credential`, `cvv`, `pin`): nothing is learned for such a field. | E4.2, §11 Données |
| `MemoryValue` | `domain.teamcontext` | the value learned, as text (`CUS-20931`) | A JSON string without its quotes, a number or a boolean as written, a text that is not JSON as typed; never an object, an array or `null`, nor more than 128 characters, nor a control character, nor a masked value, nor a value shaped as a key or token; written as a YAML list item, plain when YAML reads it back unchanged, else between double quotes. | E4.2, §11 Données |
| `TeamMemory` | `domain.teamcontext` | the `MemoryEntry` values of a team space (a `LearnedValue`, field and value, and its `MemoryVerdict`, confirmed or discarded), a first-class collection | A value is proposed for promotion with at least 3 confirmations (`Confirmations`), never once discarded, and not held by a memory file (`PromotedMemory`); the proposals the most confirmed first, then by field and value. | E4.2, H1 |
| `PromotedMemory` | `domain.teamcontext` | the memory files of `.foundry/memory/` (`TeamDictionary` values), a first-class collection | Tells whether a file holds a learned value for its field, and the first file whose field is a given one. | E4.2, §10 |
| `MemoryText` | `domain.teamcontext` | the text of a memory file revised by a promotion | Adds the value as one more list item written like the last one (indentation and dash), the final line ending kept or added; a new file is `<field>:` then `  - <value>`. | E4.2 |
| `GherkinMappings` | `domain.teamcontext` | the section `gherkin` of `.foundry/mappings.yaml`: its `scenarios` (each a `ref` and an `operation`) and its `steps` (each a `pattern` and an `operation`), as `GherkinMapping` values in file order | Each `GherkinMapping` has a non-blank source (the `ref` or the `pattern`) and an `OperationKey`. No section, or no file: no mapping (tags still link). | E1.3, §10, §14 |

## Use cases

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `ListDictionaries` | Query, Read Model `DictionaryList` | `application.teamcontext.query` | `TeamFolder` | §11 Isolation (NFR-001) |
| `RetrieveTeamSettings` | Query, Read Model `TeamSettings` | `application.teamcontext.query` | `TeamFolder` | E1.7, E1.16, §10, §11 Languages |
| `RetrieveGenerationSeed` | Query (published), Read Model `GenerationSeed` | `application.teamcontext.api` | `TeamFolder` | E1.7 (FR-107) |
| `RetrieveGenerationSettings` | Query (published), Read Model `GenerationSettings` | `application.teamcontext.api` | `TeamFolder` | E1.1, E1.7, E1.16, §9 (stories #16, #55) |
| `RepositoryAccess` | Query (published): whether a team space may reach a repository | `application.teamcontext.api` | `TeamRepositories` | E1.1, E1.5, §11 Isolation |
| `RetrieveGherkinMappings` | Query (published), Read Model `MappedScenarios` | `application.teamcontext.api` | `TeamMappings` | E1.3, §14 (story #18) |
| `RetrieveTrafficMappings` | Query (published to Test design), answers `MappedFlows`: each entry of the section `traffic` of `.foundry/mappings.yaml` as a `MappedFlow` (service, API name, API version, text), in file order | `application.teamcontext.api` | `TeamTrafficMappings` | E2.4, §14 |
| `RetrieveAiChoice` | Query (published to Test design), Read Model `AiChoice` | `application.teamcontext.api` | `TeamAiChoices` | E4.5, §9 rank 6 (story #58) |
| `RetrievePrimarySource` | Query (published to Contract governance), answers the shared-kernel `PrimarySource`: `microcks` or `git`, the repository by default | `application.teamcontext.api` | `TeamContractSources` | E2.4, §10 |
| `RetrieveTeamDictionaries` | Query (published to Test design), answers the team's dictionaries as `DictionaryValues` (name, field, values), in name order, whether or not the team set a seed | `application.teamcontext.api` | `TeamFolder` | E2.8 |
| `RetrieveTeamSetup` | Query, Read Model `SetupOverview` | `application.teamcontext.query` | `TeamSetups` | E5.6 |
| `SetUpTeamSpace` | Command, Domain Event `TeamSpaceSetUp` (recorded in the team folder), Read Model `SetupOverview` | `application.teamcontext.command` | `TeamSetups`, `TeamBindings`, `SetupJournal` | E5.6, §10, §11 Isolation, §11 Audit |
| `IdentifyRepositoryOwner` | Query (published): the team spaces an administrator bound a repository to, the narrowest binding first (`RepositoryOwners`, `TeamBinding`); common without a repository or a binding | `application.teamcontext.api` | `InstanceBindings` | §11 Isolation, E5.6 |
| `RepositoryDeclaration` | Query (published): whether a team space may read a repository at its first launch, only one an administrator bound to it | `application.teamcontext.api` | `TeamBindings` | E5.6, §11 Isolation |
| `RetrieveDeclaredContractFiles` | Query (published to Test design), answers an optional `DeclaredContractFiles`: the `RepositoryName` and `ContractFilePattern` of the team's first launch | `application.teamcontext.api` | `TeamSetups` | E1.9, E5.6 |
| `RetrieveAuditRuleChoices` | Query (published to Contract governance), answers an optional `AuditRuleChoices`: the version, the sets turned on and the level of each rule the team wrote in `.foundry/rules/audit.yaml`, as text | `application.teamcontext.api` | `TeamAuditRules` | E1.18, FR-118 |
| `RetrieveTeamFolder` | Query, Read Model `TeamFolderOverview` | `application.teamcontext.query` | `TeamFolder`, `TeamFolderFiles`, `TeamRepositories` | E5.3, §11 Isolation |
| `ReviseTeamFolder` | Query (published), Read Model `TeamFolderRevision` | `application.teamcontext.api` | `TeamFolder`, `TeamFolderFiles`, `MemoryJournal` (a memory file) | E5.3, E4.2, §10 |
| `RememberCorrection` | Command (published to Proposal and decision), Domain Event `LearnedValueConfirmed` | `application.teamcontext.api` | `MemoryJournal` | E4.2, H1 |
| `RetrieveTeamMemory` | Query, Read Model `TeamMemoryOverview` | `application.teamcontext.query` | `MemoryJournal`, `TeamFolder` | E4.2, §11 Isolation |
| `DiscardLearnedValue` | Command, Domain Event `LearnedValueDiscarded` | `application.teamcontext.command` | `MemoryJournal`, `TeamFolder` | E4.2 |

Each takes the `TeamSpaceId` of the caller and reads only that team space's folder: the content of another team space is never reachable through them (AC-01).

### Published contract `application.teamcontext.api`

The only part of the context other contexts call (CONTRIBUTING.md § Where code belongs, row « Contract used by another context »).

| Operation | Consumer today | Inputs | Outputs |
| --- | --- | --- | --- |
| `RetrieveGenerationSeed` | none in production since story #16 (kept: additions only) | `TeamSpaceId` | `GenerationSeed`, a published record holding the team's `Seed` (shared kernel); refuses with `SeedMissing` (file, key) when the configuration has none |
| `RetrieveGenerationSettings` | Test design (`GenerateExamples`, `GenerateExamplesFromScenarios`) | `TeamSpaceId` | `GenerationSettings`: the `Seed` and the `ExamplesMode` (shared kernel), the language as text (`fr`, `en`: the PR language until the space has a language and a country of its own) and, since story #55, the dictionaries as `DictionaryValues` records (file name, targeted field, values as text), in file-name order, empty without dictionary; and the files of `.foundry/memory/` as `DictionaryValues` too (`memory`, rank 4, E4.2), refused with `MemoryFileNotReadable` like a dictionary; refuses with `SeedMissing` like `RetrieveGenerationSeed`, and with `DictionaryNotReadable`; `handleIfSeeded` gives none instead of `SeedMissing`, for Test design's `ProposeTrafficExamples`, which keeps masked values to complete without seed (E2.15) |

| `ReviseTeamFolder` | Proposal and decision (`PreviewTeamFolderChange`, `OpenTeamFolderPullRequest`) | `TeamSpaceId`, a dictionary name and its edited text, or a confidence threshold as text | `TeamFolderRevision`: the file's repository path (`.foundry/dictionaries/<name>`, `.foundry/config.yaml`), its current and its revised text; refuses with `DictionaryNotFound` (a name that is not one of the team space's dictionaries, a blank one included), `DictionaryLineEmpty`, `DictionaryNotReadable` (the revised text read as a generation reads it), `ConfidenceThresholdInvalid`, `ConfigurationNotFound` (a threshold edit when the team space has no `config.yaml` of its own: revising an empty text would replace the whole file). An edited dictionary is written with the line endings of its file (`\r\n` when it has one) and keeps its final line ending, or its absence: an edit typed in the web page changes only the lines the person changed. Writes nothing. A memory edit (a field and a value, E4.2) revises the first file of `.foundry/memory/` that targets the field, adding the value as one more item written like its last one, or creates `.foundry/memory/<field>.yaml` (current text empty); refused with `LearnedValueNotFound` unless the team space proposes that value, and `MemoryFileNotReadable` when the revised file would not read. |
| `RetrieveGherkinMappings` | Test design (`GenerateExamplesFromScenarios`, `TraceScenarios`) | `TeamSpaceId` | `MappedScenarios`: the reference mappings and the pattern mappings, each a source as text and an `OperationKey` (shared kernel), in file order |
| `RememberCorrection` | Proposal and decision (`CorrectItem`) | `TeamSpaceId`, the corrected path and value as written, the reviewer | nothing: appends `LearnedValueConfirmed` when the correction teaches a value (§ Team memory), never refuses |
| `RetrieveTrafficMappings` | Test design (`BindTrafficFlows`, `ListTrafficCandidates`, through `TrafficFlows`) | `TeamSpaceId` | `MappedFlows`: `MappedFlow` records (service, API name, API version, all text), in file order; none when the file, its section or its entries are missing or unreadable |
| `RetrieveAiChoice` | Test design (`GenerateExamples`, `ListAiEngines`) | `TeamSpaceId` | `AiChoice`: the `AiProvider` (shared kernel) the key `ai` of `config.yaml` names, none when absent, `none` or not a provider name: the team space allows no AI (E4.5) |
| `RetrievePrimarySource` | Contract governance (`ListContractSources`, `CorrectContract`, the audit overview) | `TeamSpaceId` | `PrimarySource` (shared kernel): `MICROCKS` when `sources.primary` of `config.yaml` is `microcks`, `GIT` otherwise |
| `RetrieveAuditRuleChoices` | Contract governance (`AuditContracts`, `ListContractAudits`, `ListAuditRules`, through `TeamRulesets`) | `TeamSpaceId` | an optional `AuditRuleChoices` (`version`: a whole number from 1, `sets`: names, `levels`: rule → `error`, `warning` or `disabled`, all text), empty when the team space has no `.foundry/rules/audit.yaml`; refuses with `AuditRulesNotReadable` a file that is empty, not YAML, writes a key twice, is not of that shape (a version beyond an `int` included), cannot be read, is a symbolic link to nothing, or whose real path leaves the team folder. The names are not judged here: Contract governance refuses those it does not know. |

`generators.format` v1 (rank 5 of PRD §9) draws its values from this seed (story #16); the dictionaries feed rank 3 (story #55). Each call reads the team folder again: nothing is cached, so the next generation uses a dictionary changed in the repository (story #55 AC-02). The memory (rank 4) extends the same package (E4.2). **Evolution rule:** additions only; a reader ignores what it does not know; no field changes meaning or is removed.

## Team memory

The memory of a team space (E4.2, PRD H1, [team memory](../domain/event-model/team-memory/README.md)) learns in Foundry and is promoted by pull request. Proposal and decision tells Team context each correction a person made (`RememberCorrection`); Team context keeps the learned value (`MemoryField`, `MemoryValue`) as a `LearnedValueConfirmed` entry of its `MemoryJournal`, unless the field names a credential, the value is masked, shaped as a secret, not a scalar or out of bounds, or was discarded. `TeamMemory`, read back from the journal, proposes the values confirmed at least 3 times that no file of `.foundry/memory/` holds yet (`PromotedMemory`); `DiscardLearnedValue` appends `LearnedValueDiscarded`, after which the value is never proposed again. A promotion is a team folder change (`ReviseTeamFolder`, memory edit) opened by a person as a pull request; the journal is never read by a generation, which reads only the merged files of `.foundry/memory/` (§11 Reproductibilité). Every query and command takes the caller's `TeamSpaceId`: another team's memory is never reached.

## Refusals

| Refusal | Raised by | Reason and parameters | Message (message files of `foundry-app`) |
| --- | --- | --- | --- |
| `SeedMissing` | `TeamConfiguration` | file `.foundry/config.yaml`, key `seed` | « graine manquante dans .foundry/config.yaml (clé « seed ») » — story #32, example 3, with the key named (AC-03) |
| `PrLanguageNotSupported` | `PrLanguage` | the value read | names the supported languages, `fr` and `en` |
| `ExamplesModeNotSupported` | `ExamplesMode` | the value read | names the supported modes, `required-only` and `complete` |
| `RepositoryNotReached` | `BoundRepositories` (shared kernel refusal) | the repository | HTTP 404, as for a repository that does not exist. « repository {0} not found among those this team space may use » |
| `TeamSpaceConfiguredInRepository` | `SetupState` | none | HTTP 409. « this team space already has a .foundry/config.yaml, written by hand or unreadable (empty, not YAML, not a mapping): its first launch is over; fix that file in its repository » |
| `DeliveryChannelNotSupported` | `DeliveryChannel` | the value read | HTTP 400. names the supported deliveries, `pull-requests` and `zip` |
| `MicrocksAddressInvalid` | `MicrocksLink`, `ServiceAccount` | the value read | HTTP 400. « Microcks needs an http or https URL and a service account » |
| `ContractFilePatternInvalid` | `ContractFilePattern` (shared kernel) | the value read | HTTP 400. « {0} is not a pattern of contract files, such as **/openapi.{yaml,json} » |
| `DictionaryNotReadable` | `TeamDictionary`, and `TeamFolder` while it reads a file | the dictionary file name | HTTP 422. « dictionary {0} not readable in .foundry/dictionaries: a field name, then one value per line or list item »; French text « dictionnaire {0} illisible dans .foundry/dictionaries : un nom de champ, puis une valeur par ligne ou par élément de liste » |
| `DictionaryNotFound` | `ReviseTeamFolder` | the dictionary name | HTTP 404. « dictionary {0} not found in .foundry/dictionaries »; the same for a dictionary of another team space (§11 Isolation) |
| `DictionaryLineEmpty` | `DictionaryText` | the dictionary name, the line number | HTTP 422. « empty line {1} in dictionary {0} »; French text « ligne vide en {1} dans le dictionnaire {0} » |
| `ConfidenceThresholdInvalid` | `ConfidenceThreshold` | the text read or typed | HTTP 422. « confidence threshold {0} invalid: a decimal from 0 to 1 with at most two decimals »; `RetrieveTeamFolder` does not refuse it, it gives the text as written, marked not valid, so that it can be fixed |
| `LearnedValueNotFound` | `ReviseTeamFolder`, `DiscardLearnedValue` | the field and the value as given | HTTP 404. « value {1} of {0} is not proposed by this team space's memory »; the same for a value of another team space (§11 Isolation), one out of bounds, one discarded or promoted already |
| `MemoryFileNotReadable` | `TeamFolder`, `ReviseTeamFolder` | the memory file name | HTTP 422. « memory file {0} not readable in .foundry/memory: one field name holding a list of values » |
| `ConfigurationNotFound` | `ReviseTeamFolder` | none | HTTP 404. « no .foundry/config.yaml of this team space to change: add it to the team folder first » |

## Gateway

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `TeamFolder` | Application, `application.teamcontext.port` | « Read the `.foundry/` folder of this team space: its configuration, the names of its dictionaries, their content, and its memory files. » The memory files (E4.2) are the `.yaml` and `.yml` files of `.foundry/memory/`, in name order, read with the YAML rules of a dictionary and the same real-path rule; one that does not read is refused with `MemoryFileNotReadable`. No file-system or YAML type in its signature. | `infrastructure.filesystem`: reads `<directory>/<team space>/.foundry/config.yaml` with Jackson YAML (keys `seed`, `prLanguage`, `examples`) and lists the `.csv`, `.yaml` and `.yml` files of `dictionaries/` in name order. Dictionary content, UTF-8 (story #55): a CSV has one column, its first non-blank line the targeted field, each next non-blank line one value, trimmed, a value between double quotes taken without them (`""` for a quote); a YAML file is a mapping of one key, the targeted field, to a list of scalars, an empty item (`~`, `null` or nothing) skipped like a blank CSV line. Any other shape (several columns, a plain list, several keys, a nested value, an alias `*name`) or a file that is not UTF-8 text is refused with `DictionaryNotReadable`. A team space reaches only its own folder: the `TeamSpaceId` is a slug (`domain.shared`), so no path can leave the directory, and a dictionary whose real path leaves `<directory>/<team space>/` (a symbolic link to another team's file or folder, §11 Isolation) is refused with `DictionaryNotReadable`. |
| `TeamRepositories` | Application, `application.teamcontext.port` | « Which repositories does this team space allow? » Returns `AllowedRepositories` (`domain.teamcontext`, a first-class collection of `RepositoryName`, shared kernel), none by default. Test design asks before reading a contract in a repository, Proposal and decision before opening a pull request, both through `RepositoryAccess`, before any forge is asked. | `infrastructure.filesystem` (`FileSystemTeamFolder`): the key `repositories` of `config.yaml`, by forge, `repositories: {github: [payments/order-api], azure-devops: [contoso/Payments/order-api]}`; a forge Foundry does not know, or a name that is not one of its repositories, allows nothing. |
| `TeamFolderFiles` | Application, `application.teamcontext.port` | « What is the text of this dictionary, of the configuration of this team space? How would a generation read this dictionary text? » A gateway beside `TeamFolder`, for the editing of E5.3: only `RetrieveTeamFolder` and `ReviseTeamFolder` read whole texts. | `infrastructure.filesystem` (`FileSystemTeamFolder`): the UTF-8 text of `config.yaml` (none when absent, not UTF-8 text, or when its real path leaves `<directory>/<team space>/`; such a `config.yaml` also gives no seed and allows no repository through `TeamFolder` and `TeamRepositories`, §11 Isolation) and of a dictionary of the team space (absent when not one of its dictionaries; same real-path rule as `TeamFolder`); the dictionary text read with the same CSV and YAML rules as `readDictionaries`. Writes nothing: the folder changes only through the pull request a person opens (principle 1). |
| `TeamMappings` | Application, `application.teamcontext.port` | « Read the Gherkin mappings of this team space. » Returns `GherkinMappings`. A gateway of its own, beside `TeamFolder`, because only the Gherkin generation reads that section of `mappings.yaml`. | `infrastructure.filesystem`: reads `<directory>/<team space>/.foundry/mappings.yaml` with Jackson YAML, section `gherkin`, lists `scenarios` (`ref`, `operation`) and `steps` (`pattern`, `operation`); an entry without its source or its operation links nothing, so its scenarios show as uncovered. |
| `TeamTrafficMappings` | Application, `application.teamcontext.port` | « Read the flow → contract mappings of this team space. » (E2.4) Returns `TrafficMappings` (`TrafficMapping`: a service name and an `ApiIdentity`). | `infrastructure.filesystem` (`FileSystemTeamMappings`): section `traffic`, a list of `service`, `api`, `version`; an entry missing one of them is skipped (a value over 255 characters then names nothing in Test design); a file over 1 MiB, not YAML, or whose real path leaves `<directory>/<team space>/` reads as no mapping, logged without its content. |
| `TeamContractSources` | Application, `application.teamcontext.port` | « Which source does this team space designate primary? » Returns `PrimarySource`. | `infrastructure.filesystem` (`FileSystemTeamFolder`): the key `sources.primary` of `config.yaml`; `microcks` designates Microcks, anything else, or nothing, the repository. |
| `TeamAiChoices` | Application, `application.teamcontext.port` | « Which AI provider did this team space choose? » Returns an optional `AiProvider`. | `infrastructure.filesystem` (`FileSystemTeamFolder`): the key `ai` of `config.yaml` (`ai: copilot-cli`); a missing file or key, `none`, or a value that is not a provider name: none. |
| `TeamAuditRules` | Application, `application.teamcontext.port` | « What did this team space choose for its audit? » Returns an optional `AuditRuleChoices`. | `infrastructure.filesystem.FileSystemTeamAuditRules`: reads `<directory>/<team space>/.foundry/rules/audit.yaml` with Jackson YAML (`version`, default 1; `sets`, a list of names; `levels`, a mapping of names), strict about keys written twice, read again at each call; a symbolic link leaving the team folder or pointing to nothing, and a file that cannot be read, read as not readable. Writes nothing. |

| `MemoryJournal` | Application, `application.teamcontext.port` | « Remember this confirmation or this discard of a learned value, by whom; what does this team space remember? » Takes a `MemoryEntry` and its author, returns the `TeamMemory`. | `infrastructure.persistence.teamcontext.FileMemoryJournal`: one JSON line per entry (`field`, `value`, `verdict`, `author`, `at`) in `<foundry.decisions.directory>/<team space>/memory.jsonl`, appended under an exclusive file lock and read under a shared one, shared by every replica; a line it cannot read, or out of the bounds of a field and a value, is skipped with a warning; at most 100,000 lines are read, the most recent kept. |
| `TeamSetups` | Application, `application.teamcontext.port` | « In which state is this team space's setup, what did its first launch choose, record these choices. » Returns `SetupState` and `TeamSetup`; takes a `TeamSetup` to record. | `infrastructure.filesystem.FileSystemTeamSetups`: reads and writes `<directory>/<team space>/.foundry/config.yaml` with Jackson YAML, keeping every key it does not write. It writes the key `setup` (`contracts: {forge, repository, files}`, `delivery`, `microcks: {url, serviceAccount}` or `skipped`, `traffic: skipped`, `ai: none`), adds the repository under `repositories.<forge>`, replacing the repository of a previous run, and writes `seed: <team space>` when there is no seed. Microcks skipped and no `mappings.yaml`: writes one with an empty `traffic` section and a comment naming `service.name`. Writes go to a temporary file in the same folder, then `Files.move` with `ATOMIC_MOVE`, one at a time per team space; `mappings.yaml` is created with `CREATE_NEW` and `NOFOLLOW_LINKS`. A `.foundry` folder or `config.yaml` that is a symbolic link, or whose real path leaves `<directory>/<team space>/`, reads as configured in the repository and is never written; so does a `config.yaml` that is present but empty, not YAML or not a mapping, so a hand-written file with a typo is never overwritten: only a missing `config.yaml` is a first launch. |
| `TeamBindings` | Application, `application.teamcontext.port` | « Which repositories did an administrator bind to this team space? » Returns `BoundRepositories`, none by default. | `infrastructure.teamspace.ConfiguredTeamBindings`: the instance settings `foundry.github.team-bindings` (`<team space>=<owner>/*` or `<team space>=<owner>/<repository>`, comma separated; Helm `teamSpaces.githubBindings`) and `foundry.azure-devops.team-bindings` (`<team space>=<organization>/*`, `<organization>/<project>/*` or `<organization>/<project>/<repository>`; Helm `teamSpaces.azureDevOpsBindings`); a malformed entry stops the start, naming its setting. A scope covers the repositories of its forge only, whatever their case. |
| `InstanceBindings` | Application, `application.teamcontext.port` | « Which team space did the administrator bind each repository to? » Returns `RepositoryOwners`, every binding of the instance, to tell the owner of an API. | `infrastructure.teamspace.ConfiguredTeamBindings`, the same setting. |
| `SetupJournal` | Application, `application.teamcontext.port` | « Journal who ran this first launch, when, and what it chose. » | `infrastructure.persistence.teamcontext.FileSetupJournal`: one JSON line per run in `<foundry.decisions.directory>/<team space>/setups.jsonl`, appended under a file lock (§11 Audit), before the team folder is written: a journal that cannot be written stops the run. |

## Components

```mermaid
flowchart LR
  ListDictionaries[ListDictionaries: Query] --> TeamFolder[TeamFolder: Gateway]
  RetrieveTeamSettings[RetrieveTeamSettings: Query] --> TeamFolder
  RetrieveGenerationSeed[RetrieveGenerationSeed: Query] --> TeamFolder
  TeamFolder --> TeamConfiguration[TeamConfiguration: Value Object]
  TeamFolder --> DictionaryName[DictionaryName: Value Object]
  TeamConfiguration --> Seed[Seed: Value Object]
  TeamConfiguration --> PrLanguage[PrLanguage: Value Object]
  ListDictionaries --> DictionaryList[DictionaryList: Read Model]
  RetrieveTeamSettings --> TeamSettings[TeamSettings: Read Model]
  RetrieveGenerationSeed --> GenerationSeed[GenerationSeed: Read Model]
  RetrieveGenerationSettings[RetrieveGenerationSettings: Query] --> TeamFolder
  RetrieveGenerationSettings --> GenerationSettings[GenerationSettings: Read Model]
  TeamFolder --> TeamDictionary[TeamDictionary: Value Object]
  TeamDictionary --> DictionaryName
  TeamConfiguration --> ExamplesMode[ExamplesMode: Value Object]
  RetrieveGherkinMappings[RetrieveGherkinMappings: Query] --> TeamMappings[TeamMappings: Gateway]
  TeamMappings --> GherkinMappings[GherkinMappings: Value Object]
  RetrieveGherkinMappings --> MappedScenarios[MappedScenarios: Read Model]
  SetUpTeamSpace[SetUpTeamSpace: Command] --> TeamSetups[TeamSetups: Gateway]
  SetUpTeamSpace --> TeamSpaceSetUp[TeamSpaceSetUp: Domain Event]
  RetrieveTeamSetup[RetrieveTeamSetup: Query] --> TeamSetups
  RetrieveTeamSetup --> SetupOverview[SetupOverview: Read Model]
  SetUpTeamSpace --> SetupOverview
  TeamSetups --> SetupState[SetupState: Value Object]
  TeamSetups --> TeamSetup[TeamSetup: Value Object]
  TeamSetup --> ContractSource[ContractSource: Value Object]
  TeamSetup --> DeliveryPlan[DeliveryPlan: Value Object]
  DeliveryPlan --> DeliveryChannel[DeliveryChannel: Value Object]
  DeliveryPlan --> MicrocksLink[MicrocksLink: Value Object]
  MicrocksLink --> ServiceAccount[ServiceAccount: Value Object]
  RepositoryDeclaration[RepositoryDeclaration: Query] --> TeamBindings[TeamBindings: Gateway]
  SetUpTeamSpace --> TeamBindings
  SetUpTeamSpace --> SetupJournal[SetupJournal: Gateway]
  TeamBindings --> BoundRepositories[BoundRepositories: Value Object]
  BoundRepositories --> RepositoryScope[RepositoryScope: Value Object]
```
