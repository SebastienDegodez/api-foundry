# Context map

Strategic design of Microcks Foundry: the bounded contexts that exist, their subdomain type, and how they relate.
A context is a package inside each layer module (`io.github.qa.foundry.<layer>.<context>`, [ARCHITECTURE.md](../../ARCHITECTURE.md)), never a Maven module.
A context enters this map when a story makes it real; the other contexts of the [domain model proposal](../design/domain-model.md) stay proposals until then.

## Bounded contexts

| Context | Package | Subdomain | Why this type | Own terms | Since |
| --- | --- | --- | --- | --- | --- |
| Test design | `design` | Core | Named techniques and value resolution are the reason the product exists (E1.2, E1.8, §9) | Contract document, REST contract, operation, example, technique, value origin, examples file | #23 |
| Proposal and decision | `proposal` | Supporting | Principle 1 (nothing leaves without human validation) is mandatory, but review mechanics do not differentiate the product (E1.5) | Proposal, proposed file, review item, decision, pending item, approval, approved snapshot | #23 |
| Delivery | `delivery` | Generic | Packaging approved files is commodity work (E1.5) | Examples archive, archive name, archive entry | #23 |

Shared kernel `domain.shared`, owned jointly by every context:

| Type | Meaning | Rule |
| --- | --- | --- |
| `TeamSpaceId` | The team space a proposal belongs to (§11 Isolation) | Carried by every aggregate (CONTRIBUTING.md § Where code belongs). Until the team-space story (#32), the composition root supplies one default team space. |
| `OperationKey` | A REST operation written `VERB /path`, as APIExamples `v1alpha1` indexes it (PRD §5) | Upper-case verb, one space, the contract's path template. |

The web page and the HTTP resources of `foundry-app` are entry points, not contexts: they translate input into a command or query of one context and hold no business rule.

## Relationships

```mermaid
graph LR
  OAS["OpenAPI document<br/>(external, read by a parser)"] -->|"Anti-Corruption Layer: ContractReader"| TD["Test design<br/>Core"]
  PR["Proposal and decision<br/>Supporting"] -->|"Open Host Service / Published Language: SubmitProposal"| TD
  PR -->|"Open Host Service / Published Language: FindApprovedSnapshot"| DL["Delivery<br/>Generic"]
  SK["Shared Kernel<br/>TeamSpaceId, OperationKey"] -.- TD
  SK -.- PR
  SK -.- DL
```

Arrows point from upstream to downstream.

| Upstream → downstream | Pattern | Why |
| --- | --- | --- |
| OpenAPI document → Test design | Anti-Corruption Layer | Test design is Core: no parser type enters it. The `ContractReader` gateway translates an OpenAPI 3.x document into the design's own contract model and refuses any other contract kind (E1.11). |
| Proposal and decision → Test design | Open Host Service / Published Language, Anti-Corruption Layer on the Test design side | Proposal publishes one submission contract in `application.proposal.api`, the single entry to human decision (E1.5). Test design is Core, so it translates its examples into proposed files and review items in its own application layer; Proposal never sees an `Example`. |
| Proposal and decision → Delivery | Open Host Service / Published Language | Proposal publishes the approved snapshot in `application.proposal.api`. Delivery is Generic and uses that contract as published, with no translation. Delivery reads the snapshot when a person downloads; it reacts to no event. |
| All contexts | Shared Kernel `domain.shared` | Isolation by team space and the REST operation key are the same concept everywhere. Changing either changes every context. |

## Context of each story

| Story | Contexts | What the story adds |
| --- | --- | --- |
| #23 EP-001-S01 — nominal examples ZIP from an OpenAPI | Test design, Proposal and decision, Delivery | Contract inspection and nominal generation (Test design), the `Proposal` aggregate with acceptance and approval (Proposal and decision), the examples archive of an approved proposal (Delivery). |
