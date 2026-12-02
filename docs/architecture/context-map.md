# Context map

Strategic design of Microcks Foundry: the bounded contexts that exist, their subdomain type, and how they relate.
A context is a package inside each layer module (`io.github.qa.foundry.<layer>.<context>`, [ARCHITECTURE.md](../../ARCHITECTURE.md)), never a Maven module.
A context enters this map when a story makes it real; the other contexts of the [domain model proposal](../design/domain-model.md) stay proposals until then.
Delivery is one of them: in story #23 the ZIP of an approved proposal is a read of that proposal, with no state of its own, so the download belongs to Proposal and decision. Delivery becomes a context only with a delivery channel whose state must be remembered (a pull request, idempotent per revision). Coverage too: in story #31 the coverage per operation the CLI prints is a read of one proposal (`ReportOperationCoverage`, Proposal and decision); Coverage becomes a context only with projections over the facts of several contexts (traffic, transitions, E2.18, E3.5).

## Bounded contexts

| Context | Package | Subdomain | Why this type | Own terms | Since |
| --- | --- | --- | --- | --- | --- |
| Test design | `design` | Core | Named techniques and value resolution are the reason the product exists (E1.2, E1.8, §9) | Contract document, imported API, REST contract, operation, example, technique, value origin, examples file, declared error response, validation error response, constraint violation, design notice, feature document, scenario, scenario reference, step pattern, scenario link, scenario coverage | #23 |
| Proposal and decision | `proposal` | Supporting | Principle 1 (nothing leaves without human validation) is mandatory, but review mechanics do not differentiate the product (E1.5) | Proposal, proposed file, review item, decision, pending item, approval, approved snapshot, examples archive, notice, reviewer, decision reason, decision journal, delivery preview, delivery check, check report, severity, source contract | #23 |
| Team context | `teamcontext` | Supporting | The team's settings and values make each team's output its own (§10, E1.7), but reading a folder does not differentiate the product | Team folder, team configuration, seed, PR language, dictionary, Gherkin mappings | #32 |

Shared kernel `domain.shared`, owned jointly by every context:

| Type | Meaning | Rule |
| --- | --- | --- |
| `TeamSpaceId` | The team space everything belongs to: a proposal, a team folder (§11 Isolation) | Carried by every aggregate and every use case input (CONTRIBUTING.md § Where code belongs). A slug: lower-case letters, digits and `-`, starting with a letter or a digit (`payments-team`). The entry point resolves it from the caller's identity (§ Team spaces and identity). |
| `Seed` | The seed of a team's generations (E1.7) | Not blank; read from `.foundry/config.yaml` by Team context, drawn from by Test design's generators (`generators.format` v1, story #16). |
| `ExamplesMode` | Whether a generation writes required-only or complete examples (E1.16) | One of `required-only`, `complete`; `complete` when the configuration names none; any other value is refused with `ExamplesModeNotSupported`. Read from `.foundry/config.yaml` (key `examples`) by Team context, applied by Test design. |
| `OperationKey` | A REST operation written `VERB /path`, as APIExamples `v1alpha1` indexes it (PRD §5) | Upper-case verb, one space, the contract's path template. |
| `AlgorithmRef` | A versioned algorithm of the catalogue, written `boundary.values v1` or `generators.format v1` (E1.12, §8) | Identifier not empty, version at least 1. Test design runs it and cites it in the origin of every generated value; Proposal and decision cites it in an item's provenance. |
| `Language` | A language Foundry speaks: French or English (E1.21, §11 Langues) | Exactly the two supported languages; a person's preferred languages resolve to the first supported one, English otherwise. A person reads the UI, CLI and explanations in their own language; a team space writes its pull requests in its own. Never an input of generation: artefacts are never translated. |

The web page and the HTTP resources of `foundry-app`, and the commands of `foundry-cli`, are entry points, not contexts: they translate input into a command or query of one context and hold no business rule.

## Team spaces and identity

Story #32 makes the team space a real partition without a Team spaces context: no acceptance criterion needs a `TeamSpace` aggregate (export tokens, AI providers, retention stay in the [domain model proposal](../design/domain-model.md)).

- **Partition.** Every use case takes the caller's `TeamSpaceId` and reads or changes only what belongs to it: proposals (P-I4, [proposal.md](proposal.md)) and the team folder ([teamcontext.md](teamcontext.md)). Content of another team space is indistinguishable from absent content.
- **Identity (stand-alone mode, PRD H12).** `foundry-app` authenticates with OIDC (Quarkus OIDC, `hybrid`: a bearer token for API calls, the authorization-code flow for the web page). The `groups` claim of the token lists the team spaces the caller belongs to.
- **Access control.** The entry point turns the identity into one `TeamSpaceId` before calling a use case: the space named by the `Foundry-Team-Space` request header, refused with `NotATeamSpaceMember` (403) when the caller does not belong to it; without the header, the caller's only team space, refused with `TeamSpaceNotChosen` (400) when the caller belongs to none or to several. This is a translation of the identity at the boundary, like an uploaded file into a `ContractDocument`; no use case sees the identity.
- **Integrated in Microcks** (the host session is reused, PO answer of 2026-11-15): out of story #32.

## Relationships

```mermaid
graph LR
  OAS["OpenAPI document<br/>(external, read by a parser)"] -->|"Anti-Corruption Layer: ContractReader"| TD["Test design<br/>Core"]
  FEAT[".feature files<br/>(external, read by io.cucumber:gherkin)"] -->|"Anti-Corruption Layer: ScenarioReader"| TD
  PR["Proposal and decision<br/>Supporting"] -->|"Open Host Service / Published Language: SubmitProposal"| TD
  TC["Team context<br/>Supporting"] -->|"Open Host Service / Published Language: RetrieveGenerationSettings, RetrieveGherkinMappings"| TD
  FOLDER[".foundry/ folder<br/>(external, read from disk)"] -->|"Anti-Corruption Layer: TeamFolder"| TC
  MK["Microcks<br/>(external, read through its REST API)"] -->|"Anti-Corruption Layer: MicrocksContracts"| TD
  SK["Shared Kernel<br/>TeamSpaceId, OperationKey, AlgorithmRef, Seed, ExamplesMode, Language"] -.- TD
  SK -.- PR
  SK -.- TC
```

Arrows point from upstream to downstream.

| Upstream → downstream | Pattern | Why |
| --- | --- | --- |
| OpenAPI document → Test design | Anti-Corruption Layer | Test design is Core: no parser type enters it. The `ContractReader` gateway translates an OpenAPI 3.x document into the design's own contract model and refuses any other contract kind (E1.11). |
| `.feature` files → Test design | Anti-Corruption Layer | The `ScenarioReader` gateway translates the Gherkin of a feature file (`io.cucumber:gherkin`) into Test design's `Scenario` values; no Cucumber message type enters the core. The files are only read, never written (story #18). |
| Proposal and decision → Test design | Open Host Service / Published Language, Anti-Corruption Layer on the Test design side | Proposal publishes one submission contract in `application.proposal.api`, the single entry to human decision (E1.5). Its Published Language is the `SubmitProposal` command and its own records `SubmittedFile`, `ReviewItemDraft`, `ValueDraft`, `NoteDraft`, `ScenarioDraft`, `CoverageGapDraft`, `SubmittedNotice` and `ProposalNoteDraft`, made of plain fields and shared-kernel types only: no type of `domain.proposal` crosses the boundary, so Test design depends on `application.proposal.api` and `domain.shared`, never on `domain.proposal` ([proposal.md](proposal.md) § Published contract). Test design is Core, so it translates its examples into those records in its own application layer; Proposal never sees an `Example`. |
| Team context → Test design | Customer/Supplier through an Open Host Service / Published Language, Anti-Corruption Layer on the Test design side | Test design (Core) needs the team's seed, examples mode, language and dictionaries before it generates (E1.1, E1.7, E1.16, §9). Team context publishes `RetrieveGenerationSettings` in `application.teamcontext.api`; its answer holds the shared-kernel `Seed` and `ExamplesMode`, the language as text and the dictionaries as `DictionaryValues` records of plain text, so no type of `domain.teamcontext` reaches Test design, which translates the language into its own `ValueLanguage` and the dictionaries into its own `ValueDictionary` values. Since story #18 it also publishes `RetrieveGherkinMappings` (`MappedScenarios`: sources as text and `OperationKey` values), which Test design translates into its own `ScenarioMappings`. |
| Microcks → Test design | Anti-Corruption Layer | Test design reads the APIs Microcks already imported as input contracts (E1.1). The `MicrocksContracts` gateway translates Microcks services and contract resources into `ApiIdentity` values and a source-neutral `ContractDocument`; no Microcks type enters the context. Foundry only reads, with a read-only service account: Microcks never depends on Foundry (PRD principle 5, §11 Innocuité). |
| `.foundry/` folder → Team context | Anti-Corruption Layer | The `TeamFolder` gateway translates YAML, CSV and file names into `TeamConfiguration`, `DictionaryName` and `TeamDictionary`, the `TeamMappings` gateway the section `gherkin` of `mappings.yaml` into `GherkinMappings`; no YAML or file-system type enters the context. |
| `.foundry/` folder → Proposal and decision | Anti-Corruption Layer | The `PullRequestLanguages` gateway of Proposal answers from the `prLanguage` key of the team space's `.foundry/config.yaml`, read through `TeamFolder`; Proposal only sees the shared-kernel `Language`. |
| All contexts | Shared Kernel `domain.shared` | Isolation by team space, the REST operation key, the algorithm reference, the seed and the language are the same concept everywhere. Changing any of them changes every context. |

## Features

Each feature has its event model in its own folder of [docs/domain/event-model/](../domain/event-model/README.md). The issue column keeps the trace to the backlog; the feature, not the story, is the unit of the documentation.

| Feature | Contexts | What it adds | PRD | Issue |
| --- | --- | --- | --- | --- |
| [Contract inspection](../domain/event-model/contract-inspection/README.md) | Test design | Reading an OpenAPI 3.x contract and refusing any other kind (`InspectContract`, `ContractReader`). | E1.1, E1.11 | #23 (EP-001-S01) |
| [Nominal examples](../domain/event-model/nominal-examples/README.md) | Test design, Proposal and decision | Nominal generation (Test design), submitted as a proposal. | E1.1, E1.5 | #23 (EP-001-S01) |
| [Proposal review](../domain/event-model/proposal-review/README.md) | Proposal and decision | The `Proposal` aggregate with acceptance and approval, and the examples archive of an approved proposal. | E1.5, E1.10, E1.13 | #23 (EP-001-S01) |
| [Decision journal](../domain/event-model/decision-journal/README.md) | Proposal and decision | Rejecting an item with a reason; every decision journaled with its reviewer, reason and time (`DecisionJournal`, `DecisionClock`); the journal read per team space or proposal, with the delivery that followed (`ListDecisions`). | E1.13, §11 Audit | #59 (EP-002-S02) |
| [Team space](../domain/event-model/team-space/README.md) | Team context, Test design, shared kernel, entry point | The team folder and its configuration and seed (Team context); generation refused without the team's seed (Test design); `TeamSpaceId` resolved from the OIDC identity at the entry point (§ Team spaces and identity). | E1.7, §10, §11 Isolation | #32 (EP-001-S03) |
| [Declared errors and constraint negatives](../domain/event-model/declared-errors/README.md) | Test design, Proposal and decision | The technique extension point, the `declared-error` and `constraint-negative` techniques and the design notices (Test design); the notices a proposal carries to its review, added to the published language of `SubmitProposal` (Proposal and decision). | E1.2, E1.17 | #10 (EP-001-S05) |
| [Boundary values and equivalence partitions](../domain/event-model/boundary-values-and-partitions/README.md) | Test design, Proposal and decision | The versioned algorithm catalogue loaded at start-up, `boundary.values v1` and `equivalence.partitions v1`, technique selection and coverage gaps (Test design); the algorithm in each item's provenance and the coverage report in the review (Proposal and decision, through additions to `SubmitProposal`). | E1.2, E1.12, §8 | #12 (EP-001-S06) |
| Deployment on Kubernetes (no event model) | none | Image, Helm chart and health probes: deployment and operational concerns of the entry point ([ARCHITECTURE.md](../../ARCHITECTURE.md#deployment)); no context gains a command, query or event. | — | #8 (EP-001-S02) |
| [Pull request description](../domain/event-model/pull-request-description/README.md) and languages | Proposal and decision, shared kernel | `Language` in the shared kernel; the pull request description of a proposal in the team space's language (`PreparePullRequestDescription`, gateway `PullRequestLanguages`). The entry points read the user's choice (`Accept-Language`), resolve it with `Language` and pick the message files (CONTRIBUTING.md § Where code belongs, row « User-facing text »). | E1.10, E1.21, §11 Langues | #30 (EP-001-S10) |
| [Value resolution](../domain/event-model/value-resolution/README.md) | Test design, Team context, Proposal and decision, shared kernel | The value resolution chain of PRD §9 with its origins and `generators.format` v1 drawn from the seed (Test design); the examples mode and the generation settings (Team context); the value origins shown in the review (Proposal and decision); `ExamplesMode`, `AlgorithmRef` (shared kernel). | E1.7, E1.8, E1.16, §9 | #16 (EP-001-S04) |
| [Team dictionaries](../domain/event-model/team-dictionaries/README.md) | Team context, Test design, Proposal and decision | The content of the CSV and YAML dictionaries of `.foundry/dictionaries/`, published with the generation settings (Team context); rank 3 of the value resolution and the unused dictionaries (Test design); notes on the proposal as a whole (Proposal and decision). | E1.1, E1.8 | #32 (EP-001-S03), #55 (EP-001-S08) |
| [LLM simulation](../domain/event-model/llm-simulation/README.md) | Test design | No new command: `GenerateExamples` designs the examples of an OpenAI-compatible contract like any OpenAPI 3.x contract; the design notice `StreamingNotDescribed` and the guard against a streaming example the contract does not describe (Test design). Proposal and decision is unchanged: the notice travels as a `SubmittedNotice`. | E1.2, E1.4 | #83 (EP-001-S09) |
| [Delivery preview and checks](../domain/event-model/delivery-preview/README.md) and the edited [pull request description](../domain/event-model/pull-request-description/README.md) | Proposal and decision, Test design | The preview of what an approval lets out (files, diff, reason and algorithm of each change), the five checks of E1.10 behind the gateway `DeliveryChecks`, approval refused while a check fails (P-I5), the description grouped by severity and edited before approval (P-I6) (Proposal and decision); the contract submitted with the proposal for the checks (Test design, addition to `SubmitProposal`). | E1.10, E1.20 | #21 (EP-002-S01) |
| [Gherkin scenarios](../domain/event-model/gherkin-scenarios/README.md) | Test design, Team context, Proposal and decision | Scenario reading, linking (tag > reference > pattern), one example per `Examples` row with rank 2 `GherkinValues`, the scenario coverage (Test design); the section `gherkin` of `.foundry/mappings.yaml` (Team context); the scenario of a review item (Proposal and decision). | E1.3, §9 rank 2, §14 | #18 (EP-001-S07) |
| [Contracts imported in Microcks](../domain/event-model/microcks-contracts/README.md) | Test design | The APIs imported in Microcks offered as input contracts (`ListImportedApis`, `RetrieveImportedContract`, gateway `MicrocksContracts`), read with a read-only service account; Microcks unavailable is reported without blocking the other sources. | E1.1, §11 Tests | #29 (EP-002-S04) |
| [Pipeline generation](../domain/event-model/pipeline-generation/README.md) | Proposal and decision, Test design, entry point | The command `foundry generate` of `foundry-cli` chains the use cases of the web page (`InspectContract`, `GenerateExamples`, `CheckDelivery`); the coverage report per operation (`ReportOperationCoverage`) and the export of the checked files (`ExportDelivery`, through `DeliveryGate`) in Proposal and decision; an exit code that reflects only the validity of the artefacts. | E1.6, E1.10, E5.4 | #31 (EP-002-S05) |
