# Context map

Strategic design of Microcks Foundry: the bounded contexts that exist, their subdomain type, and how they relate.
A context is a package inside each layer module (`io.github.qa.foundry.<layer>.<context>`, [ARCHITECTURE.md](../../ARCHITECTURE.md)), never a Maven module.
A context enters this map when a story makes it real; the other contexts of the [domain model proposal](../design/domain-model.md) stay proposals until then.
Delivery is one of them: in story #23 the ZIP of an approved proposal is a read of that proposal, with no state of its own, so the download belongs to Proposal and decision. Delivery becomes a context only with a delivery channel whose state must be remembered (a pull request, idempotent per revision).

## Bounded contexts

| Context | Package | Subdomain | Why this type | Own terms | Since |
| --- | --- | --- | --- | --- | --- |
| Test design | `design` | Core | Named techniques and value resolution are the reason the product exists (E1.2, E1.8, §9) | Contract document, REST contract, operation, example, technique, value origin, examples file, declared error response, validation error response, constraint violation, design notice | #23 |
| Proposal and decision | `proposal` | Supporting | Principle 1 (nothing leaves without human validation) is mandatory, but review mechanics do not differentiate the product (E1.5) | Proposal, proposed file, review item, decision, pending item, approval, approved snapshot, examples archive, notice | #23 |

Shared kernel `domain.shared`, owned jointly by every context:

| Type | Meaning | Rule |
| --- | --- | --- |
| `TeamSpaceId` | The team space a proposal belongs to (§11 Isolation) | Carried by every aggregate (CONTRIBUTING.md § Where code belongs). Until the team-space story (#32), the composition root supplies one default team space. |
| `OperationKey` | A REST operation written `VERB /path`, as APIExamples `v1alpha1` indexes it (PRD §5) | Upper-case verb, one space, the contract's path template. |
| `AlgorithmRef` | A versioned algorithm of the catalogue, written `boundary.values v1` (E1.12, §8) | Identifier not empty, version at least 1. Test design runs it; Proposal and decision cites it in an item's provenance (since #12). |
| `Language` | A language Foundry speaks: French or English (E1.21, §11 Langues) | Exactly the two supported languages; a person's preferred languages resolve to the first supported one, English otherwise. A person reads the UI, CLI and explanations in their own language; a team space writes its pull requests in its own. Never an input of generation: artefacts are never translated. |

The web page and the HTTP resources of `foundry-app` are entry points, not contexts: they translate input into a command or query of one context and hold no business rule.

## Relationships

```mermaid
graph LR
  OAS["OpenAPI document<br/>(external, read by a parser)"] -->|"Anti-Corruption Layer: ContractReader"| TD["Test design<br/>Core"]
  PR["Proposal and decision<br/>Supporting"] -->|"Open Host Service / Published Language: SubmitProposal"| TD
  SK["Shared Kernel<br/>TeamSpaceId, OperationKey, AlgorithmRef, Language"] -.- TD
  SK -.- PR
```

Arrows point from upstream to downstream.

| Upstream → downstream | Pattern | Why |
| --- | --- | --- |
| OpenAPI document → Test design | Anti-Corruption Layer | Test design is Core: no parser type enters it. The `ContractReader` gateway translates an OpenAPI 3.x document into the design's own contract model and refuses any other contract kind (E1.11). |
| Proposal and decision → Test design | Open Host Service / Published Language, Anti-Corruption Layer on the Test design side | Proposal publishes one submission contract in `application.proposal.api`, the single entry to human decision (E1.5). Its Published Language is the `SubmitProposal` command and its own records `SubmittedFile`, `ReviewItemDraft`, `CoverageGapDraft` and `SubmittedNotice`, made of plain fields and shared-kernel types only: no type of `domain.proposal` crosses the boundary, so Test design depends on `application.proposal.api` and `domain.shared`, never on `domain.proposal` ([proposal.md](proposal.md) § Published contract). Test design is Core, so it translates its examples into those records in its own application layer; Proposal never sees an `Example`. |
| All contexts | Shared Kernel `domain.shared` | Isolation by team space, the REST operation key, the algorithm reference and the language are the same concept everywhere. Changing any of them changes every context. |

## Context of each story

| Story | Contexts | What the story adds |
| --- | --- | --- |
| #23 EP-001-S01 — nominal examples ZIP from an OpenAPI | Test design, Proposal and decision | Contract inspection and nominal generation (Test design), the `Proposal` aggregate with acceptance and approval and the examples archive of an approved proposal (Proposal and decision). |
| #10 EP-001-S05 — declared errors and one negative per constraint | Test design, Proposal and decision | The technique extension point, the `declared-error` and `constraint-negative` techniques and the design notices (Test design); the notices a proposal carries to its review, added to the published language of `SubmitProposal` (Proposal and decision). |
| #12 EP-001-S06 — boundary values and labelled equivalence partitions | Test design, Proposal and decision | The versioned algorithm catalogue loaded at start-up, `boundary.values v1` and `equivalence.partitions v1`, technique selection and coverage gaps (Test design); the algorithm in each item's provenance and the coverage report in the review (Proposal and decision, through additions to `SubmitProposal`). |
| #8 EP-001-S02 — deploy Foundry on Kubernetes | none | Image, Helm chart and health probes: deployment and operational concerns of the entry point ([ARCHITECTURE.md](../../ARCHITECTURE.md#deployment)); no context gains a command, query or event. |
| #30 EP-001-S10 — Foundry in French or English | Proposal and decision, shared kernel | `Language` in the shared kernel; the pull request description of a proposal in the team space's language (`PreparePullRequestDescription`, gateway `PullRequestLanguages`). The entry points read the user's choice (`Accept-Language`), resolve it with `Language` and pick the message files (CONTRIBUTING.md § Where code belongs, row « User-facing text »). |
