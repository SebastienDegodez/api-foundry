# Event model — Test design

Context: Test design (`design`, Core). Tactical design: [docs/architecture/design.md](../../architecture/design.md).
Test design holds no aggregate: it reads a contract, designs examples and submits them to Proposal and decision through its open host service.

## Story #23 — nominal examples from an OpenAPI 3.x contract

```mermaid
timeline
  title Test design — story #23
  section Command
    InspectContract : Query, raises no event
    GenerateExamples : submits the examples for review
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ContractOverview : what the loaded contract holds
    ProposalReview : read in Proposal and decision
```

### Slice D1 — Inspect a contract (AC-04, load step of AC-05)

Trigger: a person loads a contract file. A pure read: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |

Refusal: a contract that is not OpenAPI 3.x (AsyncAPI, Swagger 2.0, anything else) returns the error result `ContractNotSupported`, whose message names the supported contracts: REST, OpenAPI 3.x (E1.11). An OpenAPI 3.x contract that declares no operation returns `ContractWithoutOperation`; one that declares the same `OperationKey` twice returns `DuplicateOperation`, naming that operation. Both are answered with HTTP 422 and a message. None of these refusals changes state or raises an event.

Observed: `ContractOverview.Operations`; the `ContractNotSupported`, `ContractWithoutOperation` and `DuplicateOperation` error results and their messages.

### Slice D2 — Generate nominal examples (AC-01)

Trigger: a person asks for the examples of the loaded contract. The caller creates the proposal identifier.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4 |

`GenerateExamples` designs one nominal example per operation, writes them into one APIExamples `v1alpha1` file and submits that file as a `SubmittedFile` and one `ReviewItemDraft` per example through `SubmitProposal` (Proposal and decision, slice P1), passing the `ProposalId` identifier it received. `ProposalSubmitted` is raised by the `Proposal` aggregate. A contract that is not OpenAPI 3.x returns `ContractNotSupported`, one without operation `ContractWithoutOperation`, one with an operation declared twice `DuplicateOperation` (HTTP 422), as in D1; no proposal is submitted.

Observed: `ProposalReview.Items` (one per operation, `Technique` = `nominal`), `ProposalReview.Files` (one APIExamples file whose example responses conform to their operation's response schema).

## Story #32 — generation with the team's seed

### Slice D2 (extended) — Generate with the team's seed (AC-02, AC-03; E1.7)

Same trigger, fields and outcome as D2. Before designing, `GenerateExamples` asks Team context for the seed of `TeamSpaceId` (`RetrieveGenerationSeed`, [teamcontext.md](teamcontext.md), slice T2).

Refusal: a team configuration without seed returns the error result `SeedMissing` (`File: text`, `Key: text`); no proposal is submitted and no event is raised.

Observed: `ProposalReview.Files` of two generations of the same contract in the same team space, identical byte for byte (AC-02); the `SeedMissing` error result, its `File` and `Key` (AC-03).

## Story #10 — declared errors and one negative per constraint

```mermaid
timeline
  title Test design — story #10
  section Command
    GenerateExamples : submits nominal, declared-error and constraint-negative examples, and the design notices
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, notices
```

### Slice D3 — Generate the examples of declared errors and constraint negatives (AC-01, AC-02, AC-03)

Trigger: the same `GenerateExamples` command as D2; no new field. The design now runs the techniques `nominal` then `declared-error` ([design.md](../../architecture/design.md) § Declared errors and negatives).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4: `Items` (with `Technique`), `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse)` |

`GenerateExamples` submits, besides the files and the review item drafts of D2, one `SubmittedNotice` per `DesignNotice`. No error example is invented: an operation without error response gets only its nominal example and one notice.

Observed: `ProposalReview.Items` (`ItemName` `declared-error-404` with `Technique` = `declared-error`; `negative-format-customer.email` and `negative-required-customer.email` with `Technique` = `constraint-negative`), the examples of `ProposalReview.Files` (response status, request values), `ProposalReview.Notices` (`NoDeclaredErrorResponse` for the operation without error response, message « aucune réponse d'erreur déclarée »).

## Story #83 — simulate the LLM of an application with APIExamples

```mermaid
timeline
  title Test design — story #83
  section Command
    GenerateExamples : submits the examples of an OpenAI-compatible contract and the streaming notice
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, files, notices
```

### Slice D4 — Generate the examples of an OpenAI-compatible contract (AC-01, AC-02, AC-03)

Trigger: the same `GenerateExamples` command as D2 and D3; no new field, no new command (E1.4). The contract is an OpenAI-compatible OpenAPI 3.x contract; the techniques are those of D3 ([design.md](../../architecture/design.md) § OpenAI-compatible contracts and streaming).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | defined in [proposal.md](proposal.md), slice P4: `Items` (with `Technique`), `Files`, `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse \| StreamingNotDescribed)` |

Every operation of the contract gets its `nominal` example, whose values the contract declares; a declared `429` gets its `declared-error-429` example; an operation offering a stream it does not describe gets the notice `StreamingNotDescribed` and no example asking for the stream.

Observed: `ProposalReview.Items` (`nominal` for `POST /chat/completions`, `POST /embeddings`, `GET /models`, `GET /models/{model}`; `declared-error-429` with `Technique` = `declared-error`), the examples of `ProposalReview.Files` (request messages and roles, response role, `finish_reason`, embedding of 1536 numbers, model `gpt-4o-mini`, status `429`), `ProposalReview.Notices` (`StreamingNotDescribed` for `POST /chat/completions`, message « réponse en streaming non prise en charge : le contrat ne décrit pas le flux »).
