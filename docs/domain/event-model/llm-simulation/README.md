# LLM simulation

A team simulates the LLM its application calls by generating APIExamples from an OpenAI-compatible contract (chat completions, embeddings, models). No new command or field: the contract is an OpenAPI 3.x contract like any other.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md) (unchanged: the notice travels as a `SubmittedNotice`). Tactical design: [design.md](../../../architecture/design.md) § OpenAI-compatible contracts and streaming. PRD: E1.2, E1.4, E1.8.

```mermaid
timeline
  title LLM simulation
  section Command
    GenerateExamples : submits the examples of an OpenAI-compatible contract and the streaming notice
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, files, notices
```

## Generate the examples of an OpenAI-compatible contract

Trigger: the same `GenerateExamples` as [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples), with no technique selected; the techniques are those of [declared errors](../declared-errors/README.md) (E1.4).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items` (with `Technique`), `Files`, `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse \| StreamingNotDescribed)`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Rules:

- Every operation gets its `nominal` example, whose values the contract declares.
- A declared `429` gets no example (#626): a quota depends on the calls made before, not on the request, so its request would be the nominal one and the mock would never serve it.
- An operation offering a stream it does not describe gets the notice `StreamingNotDescribed` and no example asking for the stream.

Observed:

- `ProposalReview.Items`: `nominal` for `POST /chat/completions`, `POST /embeddings`, `GET /models`, `GET /models/{model}`; no `declared-error-429`;
- the examples of `ProposalReview.Files`: request messages and roles, response role, `finish_reason`, embedding of 1536 numbers, model `gpt-4o-mini`;
- `ProposalReview.Notices`: `StreamingNotDescribed` for `POST /chat/completions`, message « réponse en streaming non prise en charge : le contrat ne décrit pas le flux ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate the examples of an OpenAI-compatible contract | #83 AC-01, AC-02, AC-03 |
