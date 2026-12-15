# Declared errors and constraint negatives

Every error response the contract declares gets an example, and every constraint of the request body gets one negative example. Nothing is invented: an operation without error response gets a notice instead.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Declared errors and negatives. PRD: E1.2, E1.17.

```mermaid
timeline
  title Declared errors and constraint negatives
  section Command
    GenerateExamples : submits nominal, declared-error and constraint-negative examples, and the design notices
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : items with their technique, notices
```

## Generate declared errors and constraint negatives

Trigger: the same `GenerateExamples` as [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples), with no technique selected: the standard techniques run, `nominal` then `declared-error` (`declared-error` and `constraint-negative` select the same technique).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items` (with `Technique`), `Notices: list of (Operation: OperationKey, Reason: one of NoDeclaredErrorResponse)`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Besides the files and review item drafts of the nominal generation, `GenerateExamples` submits one `SubmittedNotice` per `DesignNotice`. No error example is invented: an operation without error response gets only its nominal example and one notice.

The body of an error example follows the schema its response declares. When the response imposes no body of its own (no content, a content without example nor schema, a schema without property of its own, or `application/problem+json` whose schema accepts it), the body is an RFC 9457 Problem Details: `type` `about:blank`, `title` the reason phrase of the status, `status` the status as a number, `instance` the path of the request, `detail` `<title> : <instance>`. Its media type is the one the response declares when it declares a single one, `application/problem+json` otherwise (none declared, or several, whether `application/problem+json` is among them or not); the request asks for `application/problem+json` by `Accept` when several are declared. Each member is traced to the origin `problem details` and noted `DeducedValueToReview`, never a final value. A status without a reason phrase keeps the declared body.

Observed:

- `ProposalReview.Items` by `ItemName`: `declared-error-404` with `Technique` = `declared-error`; `negative-format-customer.email` and `negative-required-customer.email` with `Technique` = `constraint-negative`;
- the examples of `ProposalReview.Files`: response status, request values;
- `ProposalReview.Notices`: `NoDeclaredErrorResponse` for the operation without error response, message « aucune réponse d'erreur déclarée ».
- the `declared-error-404` of a response without content answers `{"type": "about:blank", "title": "Not Found", "status": 404, "detail": "Not Found : /customers/by-siren/unknown-siren-404", "instance": "/customers/by-siren/unknown-siren-404"}` in `application/problem+json`, its five members noted `DeducedValueToReview`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate declared errors and constraint negatives | #10 AC-01, AC-02, AC-03; #625 AC-01, AC-02, AC-03, AC-04, AC-05 |
