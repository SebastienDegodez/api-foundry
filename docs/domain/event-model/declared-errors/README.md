# Declared errors and constraint negatives

Every error response the contract declares gets an example when a request the contract defines tells it apart from the nominal request, and every constraint of the request body, and every required query parameter or header the nominal request sends, gets one negative example. Nothing is invented: an operation without error response gets a notice instead, and an error response no request of the contract reaches gets no example (#626).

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

Rules (#626): an error example is designed only when a request the contract defines tells it apart from the nominal request, else the Microcks mock could never serve it, and a request invented to reach it would say nothing true about the API.

- The validation response (the first 400, else the first 422) gets one negative per required query parameter the nominal request sends, left out (`negative-required-<parameter>`; `negative-required-query-<parameter>` when a field of the body already gives that name, prefixed again until it is free), then one per constraint of the body, then one per required header the nominal request sends, left out (`negative-required-<header>`; `negative-required-header-<header>` when another negative already has that name, prefixed again until it is free). An optional header has none. The headers get no boundary value nor partition ([boundary values and partitions](../boundary-values-and-partitions/README.md)). The mock does not always serve these two kinds of negatives: Microcks refuses the call itself, with a 400, when the operation declares the required parameter or header ([Deduce the dispatchers of the mock](../pipeline-generation/README.md#deduce-the-dispatchers-of-the-mock)).
- A 404 gets a `declared-error-404` example when the operation declares a path parameter: its value is one the contract does not declare.
- A 401 gets a `declared-error-401` example when the operation is secured by a credential sent in a header (`Authorization`, the header of an API key); a 403 too when the operation declares no 401. Its request is replayed without the credential.
- Any other error response gets none. The design reports it as an `UnreachableError` (`Operation`, `Status`, `Reason`): `NoCredentialRequired` (a 401 or a 403 on an operation that requires no credential in a header), `CredentialValueUndefined` (a 403 beside a 401: the contract defines no credential value that would be present but not enough), `NoPathParameter` (a 404 without path parameter), `NoViolatedConstraint` (a validation response no negative tells apart), `NotTiedToRequest` (a conflict, a quota, a failure: the contract ties it to nothing a request carries). The pipeline report prints them, deduced, to review ([Deduce the dispatchers of the mock](../pipeline-generation/README.md#deduce-the-dispatchers-of-the-mock)).

The body of an error example follows the schema its response declares. When the response imposes no body of its own (no content, a content without example nor schema, a schema without property of its own, or `application/problem+json` whose schema accepts it), the body is an RFC 9457 Problem Details: `type` `about:blank`, `title` the reason phrase of the status, `status` the status as a number, `instance` the path of the request, `detail` `<title> : <instance>`. Its media type is the one the response declares when it declares a single one, `application/problem+json` otherwise (none declared, or several, whether `application/problem+json` is among them or not); the request asks for `application/problem+json` by `Accept` when several are declared. Each member is traced to the origin `problem details` and noted `DeducedValueToReview`, never a final value. A status without a reason phrase keeps the declared body.

Observed:

- `ProposalReview.Items` by `ItemName`: `declared-error-404` with `Technique` = `declared-error`; `negative-format-customer.email` and `negative-required-customer.email` with `Technique` = `constraint-negative`;
- the examples of `ProposalReview.Files`: response status, request values;
- `ProposalReview.Notices`: `NoDeclaredErrorResponse` for the operation without error response, message « aucune réponse d'erreur déclarée ».
- the `declared-error-404` of a response without content answers `{"type": "about:blank", "title": "Not Found", "status": 404, "detail": "Not Found : /customers/by-siren/unknown-siren-404", "instance": "/customers/by-siren/unknown-siren-404"}` in `application/problem+json`, its five members noted `DeducedValueToReview`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate declared errors and constraint negatives | #10 AC-01, AC-02, AC-03; #625 AC-01, AC-02, AC-03, AC-04, AC-05; #626 (no example no request reaches); #965 AC-02 (a required header left out) |
